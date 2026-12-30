using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Runtime.Bitmaps;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// The 256 colors of a palette as a 16 by 16 grid, index 0 at the top left, with outlined runs of colors.
    /// While picking is on, a click picks a color and a drag picks a run of colors in index order; the
    /// pick is reported when the mouse is released.
    /// </summary>
    internal sealed class PaletteGrid : VisualElement
    {
        public const float Size = 160f;
        const float Cell = Size / 16f;

        readonly Image m_image = new Image();
        readonly VisualElement m_overlay = new VisualElement();
        readonly List<(int First, int Count)> m_others = new List<(int, int)>();
        Texture2D m_texture;
        (int First, int Count)? m_selected;
        bool m_dragging;
        int m_dragFrom;
        int m_dragTo;

        /// <summary>True if the grid reacts to the mouse.</summary>
        public bool Picking { get; set; }

        /// <summary>Raised when a pick ends, with the first color index and the number of colors.</summary>
        public event Action<int, int> Picked;

        public PaletteGrid()
        {
            style.width = Size;
            style.height = Size;
            style.flexShrink = 0;

            foreach (var element in new VisualElement[] { m_image, m_overlay })
            {
                element.style.position = Position.Absolute;
                element.style.left = 0;
                element.style.top = 0;
                element.style.width = Size;
                element.style.height = Size;
                Add(element);
            }

            m_image.pickingMode = PickingMode.Ignore;
            m_overlay.generateVisualContent += Draw;
            m_overlay.RegisterCallback<PointerDownEvent>(OnPointerDown);
            m_overlay.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            m_overlay.RegisterCallback<PointerUpEvent>(OnPointerUp);
            m_overlay.RegisterCallback<PointerCaptureOutEvent>(_ => { m_dragging = false; m_overlay.MarkDirtyRepaint(); });

            RegisterCallback<DetachFromPanelEvent>(_ => ReleaseTexture());
        }

        /// <summary>Shows the colors of palette (IndexedImage.PaletteSize bytes); null shows nothing.</summary>
        public void SetColors(byte[] palette)
        {
            ReleaseTexture();
            if (palette == null)
                return;

            m_texture = PaletteResolver.CreatePaletteTexture(palette);
            m_image.image = m_texture;
        }

        /// <summary>Outlines the runs others thinly and selected, if any, strongly.</summary>
        public void SetMarkers(IEnumerable<(int First, int Count)> others, (int First, int Count)? selected)
        {
            m_others.Clear();
            if (others != null)
                m_others.AddRange(others);

            m_selected = selected;
            m_overlay.MarkDirtyRepaint();
        }

        void ReleaseTexture()
        {
            if (m_texture == null)
                return;

            m_image.image = null;
            SourceImages.Release(m_texture);
            m_texture = null;
        }

        static int CellAt(Vector2 point)
        {
            int x = Mathf.Clamp((int)(point.x / Cell), 0, 15);
            int y = Mathf.Clamp((int)(point.y / Cell), 0, 15);
            return y * 16 + x;
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (!Picking || evt.button != (int)MouseButton.LeftMouse)
                return;

            m_dragging = true;
            m_dragFrom = m_dragTo = CellAt(evt.localPosition);
            m_overlay.CapturePointer(evt.pointerId);
            m_overlay.MarkDirtyRepaint();
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!m_dragging)
                return;

            int cell = CellAt(evt.localPosition);
            if (cell == m_dragTo)
                return;

            m_dragTo = cell;
            m_overlay.MarkDirtyRepaint();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (!m_dragging)
                return;

            m_dragging = false;
            if (m_overlay.HasPointerCapture(evt.pointerId))
                m_overlay.ReleasePointer(evt.pointerId);

            int first = Mathf.Min(m_dragFrom, m_dragTo);
            Picked?.Invoke(first, Mathf.Abs(m_dragTo - m_dragFrom) + 1);
            m_overlay.MarkDirtyRepaint();
            evt.StopPropagation();
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            foreach (var run in m_others)
                Outline(painter, run.First, run.Count, 1f, new Color(1f, 1f, 1f, 0.8f));

            if (m_dragging)
                Outline(painter, Mathf.Min(m_dragFrom, m_dragTo), Mathf.Abs(m_dragTo - m_dragFrom) + 1, 2f, new Color(0.4f, 0.9f, 1f, 1f));
            else if (m_selected.HasValue)
                Outline(painter, m_selected.Value.First, m_selected.Value.Count, 2f, new Color(1f, 0.9f, 0.2f, 1f));
        }

        // Outlines the cells of the run, one rectangle per grid row it touches.
        static void Outline(Painter2D painter, int index, int count, float width, Color color)
        {
            if (count <= 0 || index > 255)
                return;

            int first = Mathf.Clamp(index, 0, 255);
            int last = Mathf.Clamp(index + count - 1, 0, 255);
            painter.lineWidth = width;
            painter.strokeColor = color;
            for (int row = first / 16; row <= last / 16; row++)
            {
                int from = row == first / 16 ? first % 16 : 0;
                int to = row == last / 16 ? last % 16 : 15;
                float x = from * Cell;
                float y = row * Cell;
                float w = (to - from + 1) * Cell;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, y));
                painter.LineTo(new Vector2(x + w, y));
                painter.LineTo(new Vector2(x + w, y + Cell));
                painter.LineTo(new Vector2(x, y + Cell));
                painter.ClosePath();
                painter.Stroke();
            }
        }
    }
}
