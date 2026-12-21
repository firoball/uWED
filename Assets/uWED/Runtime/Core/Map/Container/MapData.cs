using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using uWED.Runtime.Core.Map.IO;
using uWED.Runtime.Core.Map.Model;

namespace uWED.Runtime.Core.Map.Container
{
    public class MapData
    {
        private MapDataSet m_data;
        private string m_mapName;


        /// <summary>Raised synchronously after the map's contents changed (load, add, remove, region assignment).</summary>
        public event Action<MapChangeFlags> Changed;

        /// <summary>Reports a change made to the map's items outside Add/Remove, e.g. a region assigned to segment sides.</summary>
        public void NotifyChanged(MapChangeFlags flags)
        {
            if (flags != MapChangeFlags.None)
                Changed?.Invoke(flags);
        }

        public MapData() : this(null) { }

        public MapData(MapDataSet data)
        {
            //temporary - also use MapDataSet internally in future
            if (data != null)
            {
                m_data = data;
                Rebuild();
            }
            else
            {
                m_data = new MapDataSet();
            }
        }

        public IReadOnlyList<MapObject> Objects => m_data.Objects;
        public IReadOnlyList<Way> Ways => m_data.Ways;
        public IReadOnlyList<Vertex> Vertices => m_data.Vertices; 
        public IReadOnlyList<Segment> Segments => m_data.Segments;
        public IReadOnlyList<Region> Regions => m_data.Regions;

        public MapDataSet Data => m_data; 
        public string MapName => m_mapName;

        public void Load(IMapLoader loader, string name)
        {
            if ((loader != null) && loader.Load(name))
            {
                m_data = loader.Data;
                m_mapName = name;
                Rebuild();
                Debug.Log($"Map loaded: {name}");
            }
        }

        public void Write(IMapWriter writer, string name)
        {
            if (writer != null)
            {
                writer.Data = m_data;
                m_mapName = name;
                writer.Write(name);
                Debug.Log($"Map saved: {name}");
            }
        }

        public Vector2 Min()
        {
            if (Vertices.Count == 0 && Objects.Count == 0 && Ways.Count == 0)
                return Vector2.zero;
        
            Vector2 min = new Vector2(float.MaxValue,float.MaxValue);
            foreach (Vertex v in Vertices)
            {
                if (v.X < min.x) min.x = (float)v.X;
                if (v.Y < min.y) min.y = (float)v.Y;
            }
            foreach (MapObject o in Objects)
            {
                if (o.Position.X < min.x) min.x = (float)o.Position.X;
                if (o.Position.Y < min.y) min.y = (float)o.Position.Y;
            }
            foreach (Way w in Ways)
            {
                foreach (Vertex p in w.Positions)
                {
                    if (p.X < min.x) min.x = (float)p.X;
                    if (p.Y < min.y) min.y = (float)p.Y;
                }
            }

            return min;
        }

        public Vector2 Max()
        {
            if (Vertices.Count == 0 && Objects.Count == 0 && Ways.Count == 0)
                return Vector2.zero;
        
            Vector2 max = new Vector2(float.MinValue,float.MinValue);
            foreach (Vertex v in Vertices)
            {
                if (v.X > max.x) max.x = (float)v.X;
                if (v.Y > max.y) max.y = (float)v.Y;
            }
            foreach (MapObject o in Objects)
            {
                if (o.Position.X > max.x) max.x = (float)o.Position.X;
                if (o.Position.Y > max.y) max.y = (float)o.Position.Y;
            }
            foreach (Way w in Ways)
            {
                foreach (Vertex p in w.Positions)
                {
                    if (p.X > max.x) max.x = (float)p.X;
                    if (p.Y > max.y) max.y = (float)p.Y;
                }
            }

            return max;
        }

        #region MapObject interfaces

        public void Add(MapObject m)
        {
            if (m != null && !m_data.Objects.Contains(m))
            {
                m_data.Objects.Add(m);
                Reindex(MapChangeFlags.Added);
            }
        }

        public void Remove(MapObject m)
        {
            if (m != null)
            {
                m_data.Objects.Remove(m);
                Reindex(MapChangeFlags.Removed);
            }
        }

        #endregion

        #region Way interfaces

        public void Add(Way w)
        {
            if (w != null && !m_data.Ways.Contains(w))
            {
                m_data.Ways.Add(w);
                Reindex(MapChangeFlags.Added);
            }
        }

        public void Remove(Way w)
        {
            if (w != null)
            {
                m_data.Ways.Remove(w);
                Reindex(MapChangeFlags.Removed);
            }
        }

        #endregion

        #region Vertex interfaces

        public void Add(Vertex v)
        {
            if (v != null && !m_data.Vertices.Contains(v))
            {
                m_data.Vertices.Add(v);
                Reindex(MapChangeFlags.Added);
            }
        }

        public void Remove(Vertex v)
        {
            Remove(v, false);
        }

        public void Remove(Vertex v, bool force)
        {
            Remove(v, force, false);
        }
    
        public void Remove(Vertex v, bool force, bool skipSegments)
        {
            // if a Vertex was deleted as consequence of a segment deletion, this would fire an unwanted recursion 
            if (!skipSegments && v.IsConnected())
            {
                //also delete all connected segments
                List<Segment> segments = FindSegments(v);
                foreach (Segment s in segments)
                    Remove(s);
            }
            if (v != null && !v.IsConnected())
            {
                m_data.Vertices.Remove(v);
                Reindex(MapChangeFlags.Removed);
            }
            else if (v != null && force)
            {
                m_data.Vertices.Remove(v);
                Reindex(MapChangeFlags.Removed);
                Debug.LogWarning("MapData.Remove: Removed vertex was still connected.");
            }
        }

        #endregion

        #region Segment interfaces

        public void Add(Segment s)
        {
            if (s != null && !m_data.Segments.Contains(s))
            {
                s.Vertex1.Connect(s);
                s.Vertex2.Connect(s);
                m_data.Segments.Add(s);
                Reindex(MapChangeFlags.Added);
            }
        }

        public void Remove(Segment s)
        {
            if (s != null && m_data.Segments.Remove(s))
            {
                Reindex(MapChangeFlags.Removed);
                s.Vertex1.Unconnect(s);
                s.Vertex2.Unconnect(s);

                // make sure segment removal is skipped when removing vertices - otherwise unwanted recursion happens
                Remove(s.Vertex1, false, true);
                Remove(s.Vertex2, false, true);
            }
        }

        public IReadOnlyDictionary<string, int> GetObjectNames()
        {
            return m_data.Objects.GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>Number of objects carrying each name, counting only the objects whose TypeId
        /// satisfies typeFilter (null counts every object).</summary>
        public IReadOnlyDictionary<string, int> GetObjectNames(Func<int, bool> typeFilter)
        {
            if (typeFilter == null)
                return GetObjectNames();

            return m_data.Objects.Where(x => typeFilter(x.TypeId)).GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Count());
        }

        public IReadOnlyDictionary<string, int> GetSegmentNames()
        {
            return m_data.Segments.GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Count());
        }

        public IReadOnlyDictionary<string, int> GetRegionNames()
        {
            return m_data.Regions.GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Count());
        }

        public IReadOnlyDictionary<string, int> GetWayNames()
        {
            return m_data.Ways.GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Count());
        }
    
        public List<Segment> FindSegments(Vertex v)
        {
            //TODO: replace with connection list
            List<Segment> segments = new List<Segment>();
            foreach(Segment s in m_data.Segments)
            {
                if ((s.Vertex1 == v) || (s.Vertex2 == v))
                {
                    segments.Add(s);
                    Reindex(MapChangeFlags.None);
                }
            }
            return segments;
        }

        public Segment FindSegment(Vertex v1, Vertex v2)
        {
            foreach (Segment s in m_data.Segments)
            {
                if (((s.Vertex1 == v1) && (s.Vertex2 == v2)) ||
                    ((s.Vertex1 == v2) && (s.Vertex2 == v1)))
                    return s;
            }
            return null;
        }

        #endregion

        #region Region interfaces

        public void Add(Region r)
        {
            if (r != null && !m_data.Regions.Contains(r))
            {
                m_data.Regions.Add(r);
                Reindex(MapChangeFlags.Added);

            }
            // TODO: find all objects inside region and assign region
            // will need contour reference in region or contour passed as extra parameter here
        }

        public void Remove(Region r)
        {
            if (r != null)
            {
                m_data.Regions.Remove(r);
                Reindex(MapChangeFlags.Removed);
            }
            foreach (MapObject o in m_data.Objects)
            {
                o.Unconnect(r);
            }
        
        }

        #endregion

        #region Way interfaces

        public Way FindWay(Vertex v)
        {
            foreach (Way w in m_data.Ways)
            {
                if (w.Positions.Contains(v))
                    return w;
            }

            return null;
        }
        #endregion

        private void Rebuild() //TODO: this is required when loading from file
        {
            foreach (Vertex v in  m_data.Vertices)
            {
                v.Connections.Clear();
            }

            foreach (Segment s in m_data.Segments)
            {
                //TODO: some proper interface...
                s.Vertex1.Connect(s);
                s.Vertex2.Connect(s);
            }

            Reindex(MapChangeFlags.Loaded);
        }

        private void Reindex(MapChangeFlags flags)
        {
            for (int o = 0; o < m_data.Objects.Count; o++)
                m_data.Objects[o].Index = o;
        
            for (int v = 0; v <  m_data.Vertices.Count; v++)
                m_data.Vertices[v].Index = v;
        
            for (int s  = 0; s < m_data.Segments.Count; s++)
                m_data.Segments[s].Index = s;

            for (int r = 0; r < m_data.Regions.Count; r++)
                m_data.Regions[r].Index = r;
        
            for (int w = 0; w < m_data.Ways.Count; w++)
                m_data.Ways[w].Index = w;

            NotifyChanged(flags);
        }
    }
}
