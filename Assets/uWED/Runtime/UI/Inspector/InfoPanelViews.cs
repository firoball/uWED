using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Textures;
using Vertex = uWED.Runtime.Core.Map.Model.Vertex;

namespace uWED.Runtime.UI.Inspector
{
    // Vertex, Segment, Region, MapObject and Way are the project's own
    // domain types (global namespace) - bound to directly, no DTO layer.
    // All five now carry their own .Index, so it's read off the entity
    // rather than passed in separately.

    internal sealed class VertexDetailView : DetailView
    {
        readonly Label _x, _y, _z, _wayName, _wayVertexCount;

        public VertexDetailView()
        {
            _x = AddParamRow("x");
            _y = AddParamRow("y");
            _z = AddParamRow("z");
            _wayName = AddParamRow("way");
            _wayVertexCount = AddParamRow("way vertices");
        }

        /// <summary>
        /// owningWay is optional - pass it when this vertex belongs to a
        /// Way (e.g. a way vertex being hovered) to show the way's name and
        /// vertex count below the usual x/y/z; omit it (or pass null) for a
        /// vertex with no way context, e.g. a Region-boundary vertex, and
        /// those two rows stay hidden.
        /// </summary>
        public void Bind(Vertex v, Way owningWay = null)
        {
            SetHeader("Vertex", v.Index);
            SetName(null); // vertices never carry a name
            _x.text = FormatFloat((float)v.X);
            _y.text = FormatFloat((float)v.Y);
            _z.text = FormatFloat((float)v.Z);

            bool hasWay = owningWay != null;
            SetRowVisible(_wayName, hasWay);
            SetRowVisible(_wayVertexCount, hasWay);
            if (hasWay)
            {
                _wayName.text = NameDisplay.Of(owningWay.Name, typeof(Way));
                _wayVertexCount.text = owningWay.Positions.Count.ToString();
            }
        }
    }

    internal sealed class SegmentDetailView : DetailView
    {
        readonly Label _offsetX, _offsetY, _leftRegion, _rightRegion, _v1, _v2;
        readonly TextureRowHandle _left, _right;

        public SegmentDetailView()
        {
            _offsetX = AddParamRow("offset x");
            _offsetY = AddParamRow("offset y");
            _leftRegion = AddParamRow("left region");
            _rightRegion = AddParamRow("right region");
            _v1 = AddVertexSubBlock("vertex 1");
            _v2 = AddVertexSubBlock("vertex 2");
            var textureRow = AddTextureRow();
            _left = AddTextureSlot(textureRow, "left");
            _right = AddTextureSlot(textureRow, "right");
        }

        /// <summary>The textures aren't on Segment - pass them in. A single texture is shown without a badge in
        /// the first slot, two as "left" and "right".</summary>
        public void Bind(Segment s, SegmentTextures textures)
        {
            SetHeader("Segment", s.Index);
            SetName(NameDisplay.Of(s.Name, typeof(Segment)));
            _offsetX.text = FormatFloat(s.Offset.x);
            _offsetY.text = FormatFloat(s.Offset.y);
            _leftRegion.text = FormatRegionRef(s.Left);
            _rightRegion.text = FormatRegionRef(s.Right);
            SetVertexSubBlock(_v1, s.Vertex1);
            SetVertexSubBlock(_v2, s.Vertex2);
            bool single = textures.Count == 1;
            _left.SetBadge(single ? string.Empty : "left");
            _left.Set(textures.First);
            _right.SetVisible(!single);
            _right.Set(textures.Second);
        }

        static string FormatRegionRef(Region r) => r != null ? $"{NameDisplay.Of(r.Name, typeof(Region))} #{r.Index}" : "—";
    }

    internal sealed class RegionDetailView : DetailView
    {
        readonly Label _floor, _ceiling, _segmentCount;
        readonly TextureRowHandle _floorTex, _ceilingTex;

        public RegionDetailView()
        {
            _floor = AddParamRow("floor height");
            _ceiling = AddParamRow("ceiling height");
            _segmentCount = AddParamRow("segments");
            // Vertex count intentionally omitted - not needed on the panel for now.
            var textureRow = AddTextureRow();
            _floorTex = AddTextureSlot(textureRow, "floor");
            _ceilingTex = AddTextureSlot(textureRow, "ceiling");
        }

        /// <summary>Segment count isn't tracked on Region itself - pass it in. Same for the textures.</summary>
        public void Bind(Region r, int segmentCount, RegionTextures textures)
        {
            SetHeader("Region", r.Index);
            SetName(NameDisplay.Of(r.Name, typeof(Region)));
            _floor.text = FormatFloat(r.FloorHgt);
            _ceiling.text = FormatFloat(r.CeilHgt);
            _segmentCount.text = segmentCount.ToString();
            _floorTex.Set(textures.Floor);
            _ceilingTex.Set(textures.Ceiling);
        }
    }

    internal sealed class ObjectDetailView : DetailView
    {
        readonly Label _angle, _position;
        readonly TextureRowHandle _texture;

        public ObjectDetailView()
        {
            _angle = AddParamRow("angle");
            _position = AddVertexSubBlock("position");
            var textureRow = AddTextureRow();
            _texture = AddTextureSlot(textureRow, string.Empty);
        }

        /// <summary>
        /// The texture isn't on MapObject - pass it in. Angle is shown as o.Angle - 90,
        /// still in degrees (no radians) - same reference offset used
        /// elsewhere in the project for this value.
        /// </summary>
        public void Bind(MapObject o, TextureInfo texture)
        {
            SetHeader("Object", o.Index);
            SetName(NameDisplay.Of(o.Name, typeof(MapObject), o.TypeId));
            _angle.text = FormatFloat(Mathf.Repeat(o.Angle * Mathf.Rad2Deg, 360f)) + "°";
            SetVertexSubBlock(_position, o.Position);
            _texture.Set(texture);
        }
    }

    /// <summary>
    /// Way's name and vertex count only, no per-vertex breakdown - used when
    /// a way's segment (the line between two consecutive way vertices, not
    /// a real Segment object - Way has no Segment list of its own) is
    /// hovered. WayDetailView extends this with the full vertex list for
    /// the selection case.
    /// </summary>
    internal class WayBriefView : DetailView
    {
        protected readonly Label VertexCount;

        public WayBriefView()
        {
            VertexCount = AddParamRow("vertices");
        }

        public virtual void Bind(Way w)
        {
            SetHeader("Way", w.Index);
            SetName(NameDisplay.Of(w.Name, typeof(Way)));
            VertexCount.text = w.Positions.Count.ToString();
        }
    }

    /// <summary>
    /// Only ever used for a single-item selection (a way is never hovered
    /// directly - only its vertices or segments are, see WayBriefView).
    /// Vertex count varies per way, so its rows are pooled: grown on
    /// demand, hidden rather than destroyed when a shorter way follows a
    /// longer one.
    /// </summary>
    internal sealed class WayDetailView : WayBriefView
    {
        readonly List<Label> _vertexRows = new List<Label>();

        public override void Bind(Way w)
        {
            base.Bind(w);

            for (int i = 0; i < w.Positions.Count; i++)
            {
                if (i >= _vertexRows.Count)
                    _vertexRows.Add(AddVertexSubBlock($"v{i + 1}"));

                SetVertexSubBlock(_vertexRows[i], w.Positions[i]);
                SetRowVisible(_vertexRows[i], true);
            }

            for (int i = w.Positions.Count; i < _vertexRows.Count; i++)
                SetRowVisible(_vertexRows[i], false);
        }
    }

    /// <summary>
    /// Multi-select summary: at most two count rows. SetSingle for domains
    /// with one meaningful count (Region, Object), SetPair for domains with
    /// two (VertexSegment, Way).
    /// </summary>
    internal sealed class SelectionSummaryView : VisualElement
    {
        readonly Label _rowA;
        readonly Label _rowB;

        public SelectionSummaryView()
        {
            AddToClassList("info-detail-view");
            _rowA = CreateCountRow();
            _rowB = CreateCountRow();
        }

        Label CreateCountRow()
        {
            var row = new Label();
            row.AddToClassList("info-row");
            row.AddToClassList("info-row--count");
            Add(row);
            return row;
        }

        public void SetSingle(string label, int count)
        {
            SetRow(_rowA, label, count);
            HideRow(_rowB);
        }

        public void SetPair(string labelA, int countA, string labelB, int countB)
        {
            SetRow(_rowA, labelA, countA);
            SetRow(_rowB, labelB, countB);
        }

        static void SetRow(Label row, string label, int count)
        {
            row.text = $"{count}  {label}";
            row.style.display = DisplayStyle.Flex;
        }

        static void HideRow(Label row) => row.style.display = DisplayStyle.None;
    }
}
