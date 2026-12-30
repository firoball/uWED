using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// Zoomable, pannable view of a texture with a rectangle marking a pixel region. The mouse wheel zooms
    /// around the pointer, dragging empty space or with the middle or right button pans. While editable the
    /// rectangle can be moved by its inside and resized by its edges and corners, snapping to whole pixels
    /// (and optionally to power-of-two sizes). A drag only previews: the new region is reported once when
    /// the mouse is released, and Escape cancels it. Optionally a helper grid, or the cell grid of a font,
    /// is drawn over the texture.
    /// </summary>
    [UxmlElement]
    public sealed partial class BitmapRegionView : VisualElement
    {
        const float MinZoom = 0.1f;
        const float MaxZoom = 64f;
        const float ZoomStep = 1.25f;
        const float HitDistance = 6f;
        const float HandleSize = 5f;
        const float MinGridStep = 4f;

        static readonly Color RegionColor = new Color(1f, 0.9f, 0.2f, 1f);

        enum Drag { None, Pan, Move, Resize }

        readonly Image m_image = new Image();
        readonly VisualElement m_overlay = new VisualElement();

        Texture2D m_texture;
        float m_zoom = 1f;
        Vector2 m_pan;
        RectInt m_region;
        RectInt m_dragRegion;
        bool m_editable;
        bool m_fitPending;
        bool m_showRegion = true;
        bool m_snapPow2;
        int m_gridSize;
        bool m_cellGrid;
        int m_cellWidth, m_cellHeight, m_cellColumns, m_cellRows;
        bool m_cellGridValid;

        Drag m_drag;
        int m_pointerId = -1;
        Vector2 m_dragStart;
        Vector2 m_panStart;
        RectInt m_regionStart;
        bool m_left, m_right, m_top, m_bottom;

        /// <summary>Raised once when a drag of the rectangle ends, with the new region in texture pixels.</summary>
        public event Action<RectInt> RegionChanged;

        /// <summary>Raised while the rectangle is dragged, and when a drag is cancelled, with the region shown.</summary>
        public event Action<RectInt> RegionPreview;

        /// <summary>Raised when the zoom changes.</summary>
        public event Action ZoomChanged;

        public BitmapRegionView()
        {
            style.overflow = Overflow.Hidden;
            style.minHeight = 64f;
            style.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);

            m_image.style.position = Position.Absolute;
            m_image.style.left = 0;
            m_image.style.top = 0;
            m_image.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0), 0f);
            m_image.pickingMode = PickingMode.Ignore;
            Add(m_image);

            m_overlay.style.position = Position.Absolute;
            m_overlay.style.left = 0;
            m_overlay.style.top = 0;
            m_overlay.style.right = 0;
            m_overlay.style.bottom = 0;
            m_overlay.focusable = true;
            m_overlay.generateVisualContent += DrawOverlay;
            Add(m_overlay);

            m_overlay.RegisterCallback<PointerDownEvent>(OnPointerDown);
            m_overlay.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            m_overlay.RegisterCallback<PointerUpEvent>(OnPointerUp);
            m_overlay.RegisterCallback<PointerCaptureOutEvent>(_ => CancelDrag());
            m_overlay.RegisterCallback<WheelEvent>(OnWheel);
            m_overlay.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape && IsRegionDrag)
                {
                    CancelDrag();
                    evt.StopPropagation();
                }
            });
            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (m_fitPending && HasLayout)
                    Fit();
            });
        }

        /// <summary>Current zoom factor: screen pixels per texture pixel.</summary>
        public float Zoom => m_zoom;

        /// <summary>Spacing in texture pixels of the helper grid, 0 for none.</summary>
        [UxmlAttribute]
        public int GridSize
        {
            get => m_gridSize;
            set
            {
                m_gridSize = Mathf.Max(0, value);
                m_overlay.MarkDirtyRepaint();
            }
        }

        /// <summary>True if resizing the rectangle snaps its width and height to powers of two.</summary>
        [UxmlAttribute]
        public bool SnapPow2 { get => m_snapPow2; set => m_snapPow2 = value; }

        // Before the first layout pass the size is NaN, which no comparison accepts.
        bool HasLayout => layout.width > 1f && layout.height > 1f;

        bool IsRegionDrag => m_drag == Drag.Move || m_drag == Drag.Resize;

        /// <summary>Shows texture (null shows nothing) and fits it into the view.</summary>
        public void SetTexture(Texture2D texture)
        {
            bool sameSize = m_texture != null && texture != null
                && m_texture.width == texture.width && m_texture.height == texture.height;
            m_texture = texture;
            m_image.image = texture;
            if (texture != null)
            {
                m_image.style.width = texture.width;
                m_image.style.height = texture.height;
            }

            if (!sameSize)
                Fit();
            else
                Apply();
        }

        /// <summary>Sets the marked region in texture pixels. A size of 0 or less extends to the texture's edge.</summary>
        public void SetRegion(int x, int y, int dx, int dy)
        {
            if (IsRegionDrag)
                return;

            m_region = new RectInt(x, y, dx, dy);
            m_overlay.MarkDirtyRepaint();
        }

        /// <summary>Shows or hides the marked region.</summary>
        public void SetRegionVisible(bool visible)
        {
            m_showRegion = visible;
            m_overlay.MarkDirtyRepaint();
        }

        /// <summary>Draws a grid of columns by rows cells of the given size from the top left corner; invalid
        /// grids are drawn in red.</summary>
        public void SetCellGrid(int cellWidth, int cellHeight, int columns, int rows, bool valid)
        {
            m_cellGrid = cellWidth > 0 && cellHeight > 0;
            m_cellWidth = cellWidth;
            m_cellHeight = cellHeight;
            m_cellColumns = columns;
            m_cellRows = rows;
            m_cellGridValid = valid;
            m_overlay.MarkDirtyRepaint();
        }

        /// <summary>Removes the cell grid.</summary>
        public void ClearCellGrid()
        {
            m_cellGrid = false;
            m_overlay.MarkDirtyRepaint();
        }

        /// <summary>Allows or forbids changing the region.</summary>
        public void SetEditable(bool editable)
        {
            m_editable = editable;
            m_overlay.MarkDirtyRepaint();
        }

        /// <summary>Zooms and centers so the whole texture is visible.</summary>
        public void Fit()
        {
            if (m_texture == null)
                return;

            if (!HasLayout)
            {
                m_fitPending = true;
                return;
            }

            m_fitPending = false;
            m_zoom = Mathf.Clamp(Mathf.Min(layout.width / m_texture.width, layout.height / m_texture.height), MinZoom, MaxZoom);
            m_pan = new Vector2((layout.width - m_texture.width * m_zoom) * 0.5f, (layout.height - m_texture.height * m_zoom) * 0.5f);
            Apply();
            ZoomChanged?.Invoke();
        }

        /// <summary>Zooms and centers so the marked region fills the view.</summary>
        public void FitRegion()
        {
            if (m_texture == null || !HasLayout)
                return;

            var region = EffectiveRegion();
            m_zoom = Mathf.Clamp(Mathf.Min(layout.width / (region.width * 1.4f), layout.height / (region.height * 1.4f)), MinZoom, MaxZoom);
            m_pan = new Vector2(layout.width * 0.5f - region.center.x * m_zoom, layout.height * 0.5f - region.center.y * m_zoom);
            Apply();
            ZoomChanged?.Invoke();
        }

        /// <summary>Shows the texture at the given zoom, keeping the view's center.</summary>
        public void SetZoom(float zoom)
        {
            if (!HasLayout)
                return;

            ZoomAround(new Vector2(layout.width * 0.5f, layout.height * 0.5f), Mathf.Clamp(zoom, MinZoom, MaxZoom));
        }

        void ZoomAround(Vector2 point, float zoom)
        {
            m_pan = point - (point - m_pan) * (zoom / m_zoom);
            m_zoom = zoom;
            Apply();
            ZoomChanged?.Invoke();
        }

        void Apply()
        {
            m_image.style.translate = new Translate(m_pan.x, m_pan.y);
            m_image.style.scale = new Scale(new Vector3(m_zoom, m_zoom, 1f));
            m_overlay.MarkDirtyRepaint();
        }

        // The region as stored: a size of 0 or less extends to the edge, and it stays inside the texture.
        RectInt EffectiveRegion()
        {
            if (m_texture == null)
                return m_region;

            int x = Mathf.Clamp(m_region.x, 0, m_texture.width - 1);
            int y = Mathf.Clamp(m_region.y, 0, m_texture.height - 1);
            int dx = m_region.width > 0 ? m_region.width : m_texture.width - x;
            int dy = m_region.height > 0 ? m_region.height : m_texture.height - y;
            return new RectInt(x, y, Mathf.Min(dx, m_texture.width - x), Mathf.Min(dy, m_texture.height - y));
        }

        Rect ToView(RectInt region) => new Rect(m_pan.x + region.x * m_zoom, m_pan.y + region.y * m_zoom, region.width * m_zoom, region.height * m_zoom);

        Vector2 ToTexture(Vector2 viewPoint) => (viewPoint - m_pan) / m_zoom;

        void DrawOverlay(MeshGenerationContext context)
        {
            if (m_texture == null)
                return;

            var painter = context.painter2D;
            if (m_gridSize > 0)
                DrawGrid(painter, m_gridSize, m_gridSize, m_texture.width, m_texture.height, new Color(1f, 1f, 1f, 0.25f));

            if (m_cellGrid)
            {
                var color = m_cellGridValid ? new Color(0.3f, 1f, 0.4f, 0.6f) : new Color(1f, 0.25f, 0.25f, 0.8f);
                DrawGrid(painter, m_cellWidth, m_cellHeight, Mathf.Min(m_texture.width, m_cellWidth * m_cellColumns),
                    Mathf.Min(m_texture.height, m_cellHeight * m_cellRows), color);
            }

            if (!m_showRegion)
                return;

            var stored = EffectiveRegion();
            if (IsRegionDrag)
            {
                painter.lineWidth = 1f;
                painter.strokeColor = new Color(0.75f, 0.75f, 0.75f, 0.9f);
                Path(painter, ToView(stored));
                painter.Stroke();
            }

            var rect = ToView(IsRegionDrag ? m_dragRegion : stored);

            painter.fillColor = new Color(1f, 0.9f, 0.2f, 0.12f);
            Path(painter, rect);
            painter.Fill();

            painter.lineWidth = 3f;
            painter.strokeColor = Color.black;
            Path(painter, rect);
            painter.Stroke();

            painter.lineWidth = 1f;
            painter.strokeColor = RegionColor;
            Path(painter, rect);
            painter.Stroke();

            if (!m_editable)
                return;

            painter.fillColor = RegionColor;
            painter.strokeColor = Color.black;
            painter.lineWidth = 1f;
            float cx = rect.center.x;
            float cy = rect.center.y;
            foreach (var point in new[]
            {
                new Vector2(rect.xMin, rect.yMin), new Vector2(cx, rect.yMin), new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMin, cy), new Vector2(rect.xMax, cy),
                new Vector2(rect.xMin, rect.yMax), new Vector2(cx, rect.yMax), new Vector2(rect.xMax, rect.yMax),
            })
            {
                var handle = new Rect(point.x - HandleSize * 0.5f, point.y - HandleSize * 0.5f, HandleSize, HandleSize);
                Path(painter, handle);
                painter.Fill();
                painter.Stroke();
            }
        }

        // Draws the lines of a grid of cellWidth by cellHeight cells covering the first width by height pixels
        // of the texture. Only lines in the view are drawn, and none if the cells are too small to tell apart.
        void DrawGrid(Painter2D painter, int cellWidth, int cellHeight, int width, int height, Color color)
        {
            float stepX = cellWidth * m_zoom;
            float stepY = cellHeight * m_zoom;
            if (stepX < MinGridStep || stepY < MinGridStep)
                return;

            float left = m_pan.x;
            float top = m_pan.y;
            float right = m_pan.x + width * m_zoom;
            float bottom = m_pan.y + height * m_zoom;

            painter.lineWidth = 1f;
            painter.strokeColor = color;
            painter.BeginPath();

            int firstX = Mathf.Max(0, Mathf.FloorToInt(-m_pan.x / stepX));
            int lastX = Mathf.Min(width / cellWidth, Mathf.CeilToInt((layout.width - m_pan.x) / stepX));
            for (int i = firstX; i <= lastX; i++)
            {
                float x = left + i * stepX;
                painter.MoveTo(new Vector2(x, Mathf.Max(top, 0f)));
                painter.LineTo(new Vector2(x, Mathf.Min(bottom, layout.height)));
            }

            int firstY = Mathf.Max(0, Mathf.FloorToInt(-m_pan.y / stepY));
            int lastY = Mathf.Min(height / cellHeight, Mathf.CeilToInt((layout.height - m_pan.y) / stepY));
            for (int i = firstY; i <= lastY; i++)
            {
                float y = top + i * stepY;
                painter.MoveTo(new Vector2(Mathf.Max(left, 0f), y));
                painter.LineTo(new Vector2(Mathf.Min(right, layout.width), y));
            }

            painter.Stroke();
        }

        static void Path(Painter2D painter, Rect rect)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMax));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
        }

        void OnWheel(WheelEvent evt)
        {
            if (m_texture == null)
                return;

            float zoom = evt.delta.y < 0f ? m_zoom * ZoomStep : m_zoom / ZoomStep;
            ZoomAround(evt.localMousePosition, Mathf.Clamp(zoom, MinZoom, MaxZoom));
            evt.StopPropagation();
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (m_texture == null || m_drag != Drag.None)
                return;

            var point = (Vector2)evt.localPosition;
            m_dragStart = point;
            m_panStart = m_pan;
            m_regionStart = EffectiveRegion();
            m_dragRegion = m_regionStart;

            if (evt.button == (int)MouseButton.LeftMouse && m_editable && m_showRegion)
                m_drag = HitTest(point);
            else
                m_drag = Drag.Pan;

            if (m_drag == Drag.None)
                m_drag = Drag.Pan;

            m_pointerId = evt.pointerId;
            m_overlay.CapturePointer(m_pointerId);
            m_overlay.Focus();
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (m_drag == Drag.None)
                return;

            var point = (Vector2)evt.localPosition;
            if (m_drag == Drag.Pan)
            {
                m_pan = m_panStart + (point - m_dragStart);
                Apply();
            }
            else
            {
                DragRegion(point);
            }
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (m_drag == Drag.None)
                return;

            var drag = m_drag;
            m_drag = Drag.None;
            if (m_overlay.HasPointerCapture(m_pointerId))
                m_overlay.ReleasePointer(m_pointerId);

            if ((drag == Drag.Move || drag == Drag.Resize) && !m_dragRegion.Equals(EffectiveRegion()))
            {
                m_region = m_dragRegion;
                RegionChanged?.Invoke(m_dragRegion);
            }

            m_overlay.MarkDirtyRepaint();
            evt.StopPropagation();
        }

        // Ends a drag without applying it.
        void CancelDrag()
        {
            if (m_drag == Drag.None)
                return;

            bool region = IsRegionDrag;
            m_drag = Drag.None;
            if (m_pointerId >= 0 && m_overlay.HasPointerCapture(m_pointerId))
                m_overlay.ReleasePointer(m_pointerId);

            m_overlay.MarkDirtyRepaint();
            if (region)
                RegionPreview?.Invoke(EffectiveRegion());
        }

        // Decides what a press at point grabs: an edge or corner resizes, the inside moves.
        Drag HitTest(Vector2 point)
        {
            var rect = ToView(m_regionStart);
            m_left = Mathf.Abs(point.x - rect.xMin) <= HitDistance;
            m_right = Mathf.Abs(point.x - rect.xMax) <= HitDistance;
            m_top = Mathf.Abs(point.y - rect.yMin) <= HitDistance;
            m_bottom = Mathf.Abs(point.y - rect.yMax) <= HitDistance;

            bool insideX = point.x >= rect.xMin - HitDistance && point.x <= rect.xMax + HitDistance;
            bool insideY = point.y >= rect.yMin - HitDistance && point.y <= rect.yMax + HitDistance;
            if (!insideX || !insideY)
                return Drag.None;

            // The right and bottom edge win over the left and top one on a region too small to tell them apart.
            if (m_left && m_right) m_left = false;
            if (m_top && m_bottom) m_top = false;
            if (m_left || m_right || m_top || m_bottom)
                return Drag.Resize;

            return rect.Contains(point) ? Drag.Move : Drag.None;
        }

        void DragRegion(Vector2 point)
        {
            int width = m_texture.width;
            int height = m_texture.height;
            var region = m_regionStart;

            if (m_drag == Drag.Move)
            {
                Vector2 delta = (point - m_dragStart) / m_zoom;
                region.x = Mathf.Clamp(m_regionStart.x + Mathf.RoundToInt(delta.x), 0, width - region.width);
                region.y = Mathf.Clamp(m_regionStart.y + Mathf.RoundToInt(delta.y), 0, height - region.height);
            }
            else
            {
                Vector2 texturePoint = ToTexture(point);
                int px = Mathf.RoundToInt(texturePoint.x);
                int py = Mathf.RoundToInt(texturePoint.y);
                int right = m_regionStart.xMax;
                int bottom = m_regionStart.yMax;

                if (m_left)
                {
                    int w = right - Mathf.Clamp(px, 0, right - 1);
                    if (m_snapPow2)
                        w = NearestPow2(w, right);
                    region.x = right - w;
                    region.width = w;
                }
                else if (m_right)
                {
                    int w = Mathf.Clamp(px, m_regionStart.x + 1, width) - m_regionStart.x;
                    if (m_snapPow2)
                        w = NearestPow2(w, width - m_regionStart.x);
                    region.width = w;
                }

                if (m_top)
                {
                    int h = bottom - Mathf.Clamp(py, 0, bottom - 1);
                    if (m_snapPow2)
                        h = NearestPow2(h, bottom);
                    region.y = bottom - h;
                    region.height = h;
                }
                else if (m_bottom)
                {
                    int h = Mathf.Clamp(py, m_regionStart.y + 1, height) - m_regionStart.y;
                    if (m_snapPow2)
                        h = NearestPow2(h, height - m_regionStart.y);
                    region.height = h;
                }
            }

            if (region.Equals(m_dragRegion))
                return;

            m_dragRegion = region;
            m_overlay.MarkDirtyRepaint();
            RegionPreview?.Invoke(region);
        }

        /// <summary>The power of two nearest to value, at least 1 and at most max.</summary>
        static int NearestPow2(int value, int max)
        {
            max = Mathf.Max(1, max);
            value = Mathf.Clamp(value, 1, max);
            int lower = 1;
            while (lower * 2 <= value)
                lower *= 2;

            int upper = lower * 2;
            int result = value - lower < upper - value ? lower : upper;
            while (result > max)
                result /= 2;
            return Mathf.Max(1, result);
        }
    }
}
