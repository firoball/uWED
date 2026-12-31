using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Triangulator;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using uWED.Runtime.Core.Map.Container;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.Core.Map.Support;
using uWED.Runtime.Core.Model;
using uWED.Runtime.Core.Utilities;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.EventBus;
using uWED.Runtime.UI.Textures;
using uWED.Runtime.UI.View2D;
using Debug = UnityEngine.Debug;
using Vertex = uWED.Runtime.Core.Map.Model.Vertex;

namespace uWED.Runtime.Core.Drawers
{
    public class RegionDrawer : BaseEditorDrawer
    {
        private class ContourRenderInfo
        {
            public List<Vertex> Vertices { get; set; }

            public List<int> Triangles { get; set; }

            // Vertices as mesh positions.
            public Vector3[] Positions { get; set; }
        }

        // The floors of all areas whose Regions share name and type, drawn with one call.
        private class SurfaceBatch
        {
            public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
            public Region Region;
            public bool Textured;
            public RegionSurfaceParameters Parameters;
        }

        private List<Contour> m_contours;
        private List<ContourRenderInfo> m_renderInfos;
        private Mesh m_polygonMesh;

        private readonly Material m_wireMaterial = ServiceLocator.Get<IDefaultsProvider>().GetWireMaterial(); 
        private readonly RegionSurfaceMaterial m_surfaceMaterial =
            new RegionSurfaceMaterial(ServiceLocator.Get<IDefaultsProvider>().GetPolyMaterial());

        private const float c_flatAlpha = 0.25f;

        // Reused between rebuilds; the first m_batchCount entries are in use.
        private readonly List<SurfaceBatch> m_batches = new List<SurfaceBatch>();
        private int m_batchCount;
        private bool m_batchesDirty;
        private bool m_parametersDirty;

        // The hovered area in the map view.
        private Mesh m_hoverMesh;
        private Contour m_hoverMeshContour;

        private EditorStatus.View m_view = EditorStatus.View.Construct;

        // Looked up on use, since the format layer may register it after the drawer exists.
        private IRegionSurfaceProvider m_surfaceProvider;

        private float m_brightness;

        // The animated images the drawer repaints for.
        private readonly HashSet<ITextureSource> m_watchedTextures = new HashSet<ITextureSource>();

        private new class Colors : BaseEditorDrawer.Colors
        {
            public static readonly Color LineDarkColor = new Color(0.5f, 0.5f, 0.5f, 1.0f);
        }

        public RegionDrawer(MapData mapData) : base(mapData)
        {
            //m_enableNormals = true; //temp
            RegisterCallback<DetachFromPanelEvent>(_ => OnDetach());
            mapData.Changed += _ => m_batchesDirty = true;
            EditorEventBus.Instance.ViewChanged.Subscribe(OnViewChanged);
            EditorEventBus.Instance.BrightnessChanged.Subscribe(OnBrightnessChanged);
        }

        public override void Initialize()
        {
            m_contours = new List<Contour>();
            m_renderInfos = new List<ContourRenderInfo>();
            FindContours();
            
            m_polygonMesh = new Mesh();
            m_hoverMeshContour = null;
            m_batchesDirty = true;

            base.Initialize();
        }

        public override void SetSelectSingle()
        {
            if (m_cursorInfo.HoverRegion != null)
            {
                Region r = m_cursorInfo.HoverRegion;
                if (!m_cursorInfo.SelectedRegions.Contains(r))
                    m_cursorInfo.SelectedRegions.Add(r);
                else
                    m_cursorInfo.SelectedRegions.Remove(r);
            }
        }

        public override void Unselect()
        {
            m_cursorInfo.SelectedRegions.Clear();
        }


        protected override void SelectMultiple(Rect selection)
        {
            EditorView ev = parent as EditorView;
            if (ev != null)
            {
                foreach (Region r in m_mapData.Regions)
                {
                    if (!m_cursorInfo.SelectedRegions.Contains(r) &&
                        selection.Contains(ev.WorldToScreenSpace(r.Min)) &&
                        selection.Contains(ev.WorldToScreenSpace(r.Max))
                       )
                        m_cursorInfo.SelectedRegions.Add(r);
                }
            }
        }


        protected override Color SetSegmentColor(int i)
        {
            Color color;
            Region leftRegion = m_mapData.Segments[i].Left;
            Region rightRegion = m_mapData.Segments[i].Right;

            if (m_cursorInfo.SelectedRegions.Contains(leftRegion) ||
                m_cursorInfo.SelectedRegions.Contains(rightRegion))
                color = Colors.SelectColor;
            else if (m_cursorInfo.HoverContour != null && //segment is part of contour
                     (m_cursorInfo.HoverContour.Is(m_mapData.Segments[i].CLeft) ||
                      m_cursorInfo.HoverContour.Is(m_mapData.Segments[i].CRight))
                    )
                color = Colors.ValidColor; //TODO: proper coloring
            else if ((rightRegion != null && IsHighlightEnabled(typeof(Region), rightRegion.Name, rightRegion.TypeId)) ||
                     (leftRegion != null && IsHighlightEnabled(typeof(Region), leftRegion.Name, leftRegion.TypeId)))
                color = Colors.HighlightColor;
            else if (leftRegion != null && rightRegion != null) //two regions assigned
                color = Colors.LineDarkColor;
            else if (leftRegion != null || rightRegion != null) //one region assigned
                color = Colors.LineColor;
            else //no region created yet
                color = Colors.InvalidColor;

            return color;
        }

        protected override void PreEditorRedraw(EditorView view)
        {
            Matrix4x4 matrix = view.WorldToScreenMatrix();
            bool hovered = m_cursorInfo.HoverContour != null && m_cursorInfo.HoverRegion != null;

            if (m_view == EditorStatus.View.Design)
            {
                DrawAllSurfaces(matrix);
                if (hovered)
                {
                    m_surfaceMaterial.ApplyFlat(Colors.HoverColor, c_flatAlpha);
                    Graphics.DrawMeshNow(HoverMesh(), matrix);
                }
            }
            else if (hovered)
            {
                DrawHoveredSurface(matrix);
            }
            else
            {
                UnwatchAll();
            }

            m_wireMaterial.SetPass(0);

            /*if (hovered)
            {
                try
                {
                    List<(int, int)> diagonals =
                        PolygonTriangulator.FindSplitDiagonals(m_cursorInfo.HoverContour, out List<Vertex> dvertices);
                    foreach (var (v1, v2) in diagonals)
                        DrawLine(dvertices[v1].ScreenPosition, dvertices[v2].ScreenPosition, Colors.HoverColor);
                }
                catch { }

                //Vector2 innerPoint = ev.WorldtoScreenSpace(m_cursorInfo.HoverContour.InnerPoint);
                //DrawPoint(innerPoint, Colors.c_vertexColor, c_pointSize);
                
            }*/
        }

        private Mesh HoverMesh()
        {
            if (m_hoverMesh == null)
                m_hoverMesh = new Mesh { indexFormat = IndexFormat.UInt32 };

            if (m_hoverMeshContour != m_cursorInfo.HoverContour)
            {
                m_hoverMeshContour = m_cursorInfo.HoverContour;
                ContourRenderInfo cri = m_renderInfos[m_contours.IndexOf(m_hoverMeshContour)];
                m_hoverMesh.Clear();
                m_hoverMesh.vertices = cri.Positions;
                m_hoverMesh.SetTriangles(cri.Triangles, 0);
            }

            return m_hoverMesh;
        }

        // The hovered floor alone, textured, or a flat hover color if it has no texture.
        private void DrawHoveredSurface(Matrix4x4 matrix)
        {
            RegionSurfaceParameters parameters = default;
            bool found = SurfaceProvider != null &&
                         SurfaceProvider.TryGetSurface(m_cursorInfo.HoverRegion, RegionSurface.Floor,
                             m_mapData.Objects, out parameters);

            if (!found || !m_watchedTextures.Contains(parameters.Texture))
            {
                UnwatchAll();
                if (found)
                    Watch(parameters.Texture);
            }

            Texture2D image = found ? parameters.Texture.DisplayTexture : null;
            if (image != null)
            {
                parameters.Brightness += m_brightness;
                m_surfaceMaterial.Apply(image, parameters, Color.white);
            }
            else
            {
                m_surfaceMaterial.ApplyFlat(Colors.HoverColor, c_flatAlpha);
            }

            Graphics.DrawMeshNow(HoverMesh(), matrix);
        }

        private void DrawAllSurfaces(Matrix4x4 matrix)
        {
            // Looked up first, so that the provider's changes are known before the parameters are read.
            IRegionSurfaceProvider provider = SurfaceProvider;

            if (m_batchesDirty)
                BuildBatches();
            if (m_parametersDirty)
                UpdateParameters(provider);

            for (int i = 0; i < m_batchCount; i++)
            {
                SurfaceBatch batch = m_batches[i];
                bool highlighted = IsHighlightEnabled(typeof(Region), batch.Region.Name, batch.Region.TypeId);
                Texture2D image = batch.Textured ? batch.Parameters.Texture.DisplayTexture : null;

                if (image != null)
                {
                    RegionSurfaceParameters parameters = batch.Parameters;
                    parameters.Brightness += m_brightness;
                    m_surfaceMaterial.Apply(image, parameters, highlighted ? Colors.HighlightColor : Color.white);
                }
                else if (highlighted)
                {
                    m_surfaceMaterial.ApplyFlat(Colors.HighlightColor, c_flatAlpha);
                }
                else
                {
                    continue;
                }

                Graphics.DrawMeshNow(batch.Mesh, matrix);
            }
        }

        private void BuildBatches()
        {
            Dictionary<Contour, Region> regions = new Dictionary<Contour, Region>();
            foreach (Segment s in m_mapData.Segments)
            {
                AddAreaRegion(regions, s.CLeft, s.Left);
                AddAreaRegion(regions, s.CRight, s.Right);
            }

            Dictionary<(string, int), SurfaceBatch> batches = new Dictionary<(string, int), SurfaceBatch>();
            m_batchCount = 0;
            for (int c = 0; c < m_contours.Count; c++)
            {
                ContourRenderInfo info = m_renderInfos[c];
                if (info.Positions == null || !regions.TryGetValue(m_contours[c], out Region region))
                    continue;

                if (!batches.TryGetValue((region.Name, region.TypeId), out SurfaceBatch batch))
                {
                    if (m_batchCount == m_batches.Count)
                        m_batches.Add(new SurfaceBatch());
                    batch = m_batches[m_batchCount++];
                    batch.Region = region;
                    batch.Positions.Clear();
                    batch.Triangles.Clear();
                    batches.Add((region.Name, region.TypeId), batch);
                }

                int offset = batch.Positions.Count;
                batch.Positions.AddRange(info.Positions);
                foreach (int index in info.Triangles)
                    batch.Triangles.Add(index + offset);
            }

            for (int i = 0; i < m_batchCount; i++)
            {
                SurfaceBatch batch = m_batches[i];
                batch.Mesh.Clear();
                batch.Mesh.SetVertices(batch.Positions);
                batch.Mesh.SetTriangles(batch.Triangles, 0);
            }

            m_batchesDirty = false;
            m_parametersDirty = true;
        }

        // Segments carry the outer or an inner contour of an area; the area is known by its outer one.
        private static void AddAreaRegion(Dictionary<Contour, Region> regions, Contour contour, Region region)
        {
            Contour area = contour?.GetGroup();
            if (area != null && region != null)
                regions[area] = region;
        }

        private void UpdateParameters(IRegionSurfaceProvider provider)
        {
            UnwatchAll();
            for (int i = 0; i < m_batchCount; i++)
            {
                SurfaceBatch batch = m_batches[i];
                batch.Textured = provider != null &&
                                 provider.TryGetSurface(batch.Region, RegionSurface.Floor, m_mapData.Objects,
                                     out batch.Parameters);
                if (batch.Textured)
                    Watch(batch.Parameters.Texture);
            }

            m_parametersDirty = false;
        }

        private IRegionSurfaceProvider SurfaceProvider
        {
            get
            {
                if (m_surfaceProvider == null && ServiceLocator.TryGet(out m_surfaceProvider))
                {
                    m_surfaceProvider.SurfacesChanged += OnSurfacesChanged;
                    m_parametersDirty = true;
                }

                return m_surfaceProvider;
            }
        }

        private void OnSurfacesChanged()
        {
            m_parametersDirty = true;
            MarkDirtyRepaint();
        }

        private void OnViewChanged(EditorStatus.View view)
        {
            m_view = view;
            UnwatchAll();
            m_parametersDirty = true;
            MarkDirtyRepaint();
        }

        private void OnBrightnessChanged(float brightness)
        {
            m_brightness = brightness;
            MarkDirtyRepaint();
        }

        private void OnDetach()
        {
            UnwatchAll();
            if (m_surfaceProvider != null)
                m_surfaceProvider.SurfacesChanged -= OnSurfacesChanged;
            m_surfaceProvider = null;
        }

        private void Watch(ITextureSource texture)
        {
            if (m_watchedTextures.Add(texture))
                texture.DisplayTextureChanged += OnTextureChanged;
        }

        private void UnwatchAll()
        {
            foreach (ITextureSource texture in m_watchedTextures)
                texture.DisplayTextureChanged -= OnTextureChanged;
            m_watchedTextures.Clear();
        }

        private void OnTextureChanged()
        {
            if (enabledSelf)
            {
                MarkDirtyRepaint();
            }
            else
            {
                UnwatchAll();
                m_parametersDirty = true;
            }
        }

        protected override void PostEditorRedraw(EditorView view)
        {

        }

        protected override void HoverTest()
        {
            EditorView ev = parent as EditorView;
            Tuple<Segment, bool> nearest = null;
            if (ev != null)
            {
                Vector2 mouseWorldPos = ev.ScreenToWorldSpace(m_mousePos);

                nearest = SegmentHelper.FindNearestSegment(m_mapData.Segments, mouseWorldPos);
                if (nearest != null)
                {
                    Contour hoverContour;
                    if (nearest.Item2) //left sided segment
                    {
                        hoverContour = nearest.Item1.CLeft;
                        m_cursorInfo.HoverRegion = nearest.Item1.Left; //TODO: support creation of regions
                    }
                    else
                    {
                        hoverContour = nearest.Item1.CRight;
                        m_cursorInfo.HoverRegion = nearest.Item1.Right; //TODO: support creation of regions
                    }

                    m_cursorInfo.HoverContour = hoverContour?.GetGroup();
                    if (m_cursorInfo.HoverContour != null && m_cursorInfo.HoverRegion != null)
                    {/*
                        // TODO: move this to future independent mesh building routine
                        float floorHgt = m_cursorInfo.HoverRegion.FloorHgt * 8;
                        float ceilHgt = m_cursorInfo.HoverRegion.CeilHgt * 8;
                        ContourRenderInfo cri = m_renderInfos[m_contours.IndexOf(m_cursorInfo.HoverContour)];
                        List<Vector3> vertices = new List<Vector3>(cri.Vertices.Count * 2);
                        vertices.AddRange(cri.Vertices.Select(v =>
                            new Vector3((float)v.X, (float)v.Y, (float)v.Z + floorHgt)));
                        vertices.AddRange(cri.Vertices
                            .Select(v => new Vector3((float)v.X, (float)v.Y, (float)v.Z + ceilHgt)));

                        List<Vector2> uvs = new List<Vector2>(cri.Vertices.Count * 2);
                        uvs.AddRange(cri.Vertices.Select(v => v.WorldPosition));
                        uvs.AddRange(cri.Vertices.Select(v => v.WorldPosition));

                        List<int> triangles = new List<int>(cri.Triangles.Count * 2);
                        //triangles.Reverse();
                        triangles.AddRange(cri.Triangles);
                        List<int> reversedTriangles = new List<int>(cri.Triangles.Select(i => i + cri.Vertices.Count));
                        reversedTriangles.Reverse();
                        triangles.AddRange(reversedTriangles);

                        m_polygonMesh.Clear();
                        m_polygonMesh.vertices = vertices.ToArray();
                        m_polygonMesh.uv = uvs.ToArray();
                        m_polygonMesh.SetIndices(triangles, MeshTopology.Triangles, 0);

                        EditorEventBus.Instance.RegionMeshChanged.Raise(m_polygonMesh);
                        */
                    }
                }
            }

            if (ev == null || nearest == null)
            {
                m_cursorInfo.HoverContour = null;
                m_cursorInfo.HoverRegion = null;
            }
        }

        private void FindContours()
        {
            List<Contour> inners = new List<Contour>();
            m_contours.Clear();

            //Step 1: Clear previous assignments
            for (int s = 0; s < m_mapData.Segments.Count; s++)
            {
                m_mapData.Segments[s].CLeft = null;
                m_mapData.Segments[s].CRight = null;
            }

            Stopwatch stopWatch = new Stopwatch();
            stopWatch.Start();
            //Step 2: Build all contours
            for (int s = 0; s < m_mapData.Segments.Count; s++)
            {
                if (m_mapData.Segments[s].CLeft == null)
                    FindContour(m_mapData.Segments[s], true, inners);
                if (m_mapData.Segments[s].CRight == null)
                    FindContour(m_mapData.Segments[s], false, inners);
            }

            stopWatch.Stop();
            Debug.Log($"contours built in {stopWatch.ElapsedMilliseconds}ms");
            stopWatch.Reset();
            stopWatch.Start();

            //Step 3: Attach inner contours to their outer contours
            for (int c = 0; c < m_contours.Count; c++)
            {
                ContourHelper.FindInnerContour(m_contours[c], inners);
            }

            stopWatch.Stop();
            Debug.Log($"Inner contours attached in {stopWatch.ElapsedMilliseconds}ms");
            stopWatch.Reset();
            stopWatch.Start();
            for (int c = 0; c < m_contours.Count; c++)
            {
                ContourRenderInfo info = new ContourRenderInfo();
                try
                {
                    info.Triangles = PolygonTriangulator.Triangulate(m_contours[c], out List<Vertex> vertices);
                    info.Vertices = vertices;
                }
                catch
                {
                    if (m_contours[c].Repair())
                    {
                        info.Triangles = PolygonTriangulator.Triangulate(m_contours[c], out List<Vertex> vertices);
                        info.Vertices = vertices;
                    }
                    else
                    {
                        Debug.LogWarning($"Failed to triangulate contour #{c}");
                    }
                }

                if (info.Vertices != null)
                {
                    info.Positions = new Vector3[info.Vertices.Count];
                    for (int v = 0; v < info.Vertices.Count; v++)
                        info.Positions[v] = info.Vertices[v].WorldPosition;
                }

                m_renderInfos.Add(info);
            }

            Debug.Log($"Polygons triangulated in {stopWatch.ElapsedMilliseconds}ms");
            stopWatch.Stop();

        }

        private void FindContour(Segment segment, bool left, List<Contour> inners)
        {
            Contour c = new Contour(segment, left, m_mapData.Segments.Count);
            if (c.IsInner)
                inners.Add(c);
            else
                m_contours.Add(c);
        }

    }
}