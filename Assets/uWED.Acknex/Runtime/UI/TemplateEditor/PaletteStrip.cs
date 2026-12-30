using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Runtime.Bitmaps;
using PaletteAsset = uWED.Acknex.Runtime.Model.Assets.Palette;
using uWED.Runtime.Editing;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Shows the colors of the file a Palette asset names, with its color ranges outlined. Selecting a range
    /// lets a click or drag in the grid set the range. Selecting an animated color shows the colors of the
    /// animation file as well: a click in the base grid sets the color, a drag in the animation grid sets
    /// the start and length. Reads and writes the session's Current Template.
    /// </summary>
    internal sealed class PaletteStrip : VisualElement
    {
        readonly Func<EditSession<AcknexAsset>> m_session;
        readonly Action m_refreshHost;
        readonly PaletteGrid m_base = new PaletteGrid();
        readonly PaletteGrid m_animation = new PaletteGrid();
        readonly VisualElement m_animationColumn = new VisualElement();
        readonly Label m_status = new Label();
        readonly Label m_animationStatus = new Label();
        string m_key;
        string m_animationKey;
        int m_range = -1;
        int m_color = -1;

        /// <summary>session gives the session to edit (null while unbound); refreshHost reloads the host's
        /// fields after the strip changed the Template.</summary>
        public PaletteStrip(Func<EditSession<AcknexAsset>> session, Action refreshHost)
        {
            m_session = session;
            m_refreshHost = refreshHost;
            style.marginTop = 6;

            var grids = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            var baseColumn = new VisualElement { style = { marginRight = 12 } };
            baseColumn.Add(m_base);
            m_status.style.whiteSpace = WhiteSpace.Normal;
            baseColumn.Add(m_status);
            grids.Add(baseColumn);

            m_animationColumn.Add(m_animation);
            m_animationStatus.style.whiteSpace = WhiteSpace.Normal;
            m_animationColumn.Add(m_animationStatus);
            m_animationColumn.style.display = DisplayStyle.None;
            grids.Add(m_animationColumn);
            Add(grids);

            m_base.Picked += OnBasePicked;
            m_animation.Picked += OnAnimationPicked;
        }

        /// <summary>Selects the range with the given index of the palette's Range list; -1 for none.</summary>
        public void SetSelectedRange(int index)
        {
            m_range = index;
            if (index >= 0)
                m_color = -1;
            Refresh();
        }

        /// <summary>Selects the animated color with the given index of the palette's Anicolor list; -1 for none.</summary>
        public void SetSelectedColor(int index)
        {
            m_color = index;
            if (index >= 0)
                m_range = -1;
            Refresh();
        }

        /// <summary>Redraws the markers and reloads the colors if a file name changed.</summary>
        public void Refresh()
        {
            var session = m_session();
            var palette = session?.Current as PaletteAsset;
            if (palette == null)
                return;

            LoadColors(m_base, m_status, palette.Palfile, ref m_key);

            bool animated = m_color >= 0 && m_color < palette.Anicolor.Count;
            m_animationColumn.style.display = animated ? DisplayStyle.Flex : DisplayStyle.None;
            if (animated)
                LoadColors(m_animation, m_animationStatus, palette.Anifile, ref m_animationKey);

            bool editing = session.IsEditing;
            bool rangeSelected = m_range >= 0 && m_range < palette.Range.Count;
            m_base.Picking = editing && (rangeSelected || animated);
            m_animation.Picking = editing && animated;

            if (animated)
            {
                var others = new List<(int, int)>();
                for (int i = 0; i < palette.Anicolor.Count; i++)
                {
                    if (i != m_color)
                        others.Add((palette.Anicolor[i].Color, 1));
                }
                m_base.SetMarkers(others, (palette.Anicolor[m_color].Color, 1));
                var entry = palette.Anicolor[m_color];
                m_animation.SetMarkers(null, (entry.Start, entry.Length));
            }
            else
            {
                var others = new List<(int, int)>();
                for (int i = 0; i < palette.Range.Count; i++)
                {
                    if (i != m_range)
                        others.Add((palette.Range[i].Index, palette.Range[i].Count));
                }
                (int, int)? selected = rangeSelected ? (palette.Range[m_range].Index, palette.Range[m_range].Count) : ((int, int)?)null;
                m_base.SetMarkers(others, selected);
            }
        }

        // Loads the colors of file into grid when the file name differs from key.
        static void LoadColors(PaletteGrid grid, Label status, string file, ref string key)
        {
            file ??= string.Empty;
            if (file == key)
                return;

            key = file;
            var image = file.Length == 0 ? null : SourceImages.Get(file, out _) as IndexedImage;
            if (image == null)
            {
                grid.SetColors(null);
                status.text = file.Length == 0 ? string.Empty : "colors not available";
                key = null;
                return;
            }

            grid.SetColors(image.Palette);
            status.text = System.IO.Path.GetFileName(image.Path);
        }

        void OnBasePicked(int first, int count)
        {
            var session = m_session();
            if (session == null || !session.IsEditing || !(session.Current is PaletteAsset palette))
                return;

            if (m_color >= 0 && m_color < palette.Anicolor.Count)
            {
                var entry = palette.Anicolor[m_color];
                entry.Color = first;
                Write(session, () => palette.Anicolor[m_color] = entry);
            }
            else if (m_range >= 0 && m_range < palette.Range.Count)
            {
                Write(session, () => palette.Range[m_range] = new PaletteRange(first, count));
            }
        }

        void OnAnimationPicked(int first, int count)
        {
            var session = m_session();
            if (session == null || !session.IsEditing || !(session.Current is PaletteAsset palette)
                || m_color < 0 || m_color >= palette.Anicolor.Count)
                return;

            var entry = palette.Anicolor[m_color];
            entry.Start = first;
            entry.Length = count;
            Write(session, () => palette.Anicolor[m_color] = entry);
        }

        void Write(EditSession<AcknexAsset> session, Action change)
        {
            session.NotifyEditing();
            change();
            session.NotifyEdited();
            m_refreshHost();
        }
    }
}
