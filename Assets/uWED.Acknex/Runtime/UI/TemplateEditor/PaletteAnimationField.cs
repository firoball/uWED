using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Runtime.Editing;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Editor of a list of PaletteAnimation entries: one row per animated color with its color, start,
    /// length and delay, a button removing the row and a button appending an entry up to the limit. Reads
    /// and writes the session's Current Template.
    /// </summary>
    internal class PaletteAnimationField : VisualElement
    {
        const float CellWidth = 56f;

        readonly PropertyInfo m_property;
        readonly Func<EditSession<AcknexAsset>> m_session;
        readonly Func<bool> m_isRefreshing;
        readonly VisualElement m_rows = new();
        readonly Button m_add;
        int m_selected = -1;

        /// <summary>Raised when a different row becomes the selected one (-1 for none).</summary>
        public event Action<int> SelectionChanged;

        /// <summary>Index of the selected entry, -1 for none. A row is selected by focusing one of its fields.</summary>
        public int Selected => m_selected;

        /// <summary>Deselects the selected entry, if any.</summary>
        public void ClearSelection() => Select(-1);

        /// <summary>Creates the editor of property, captioned caption. session gives the session to edit
        /// (null while unbound) and isRefreshing tells whether the host is currently loading its fields.</summary>
        public PaletteAnimationField(PropertyInfo property, string caption, Func<EditSession<AcknexAsset>> session, Func<bool> isRefreshing)
        {
            m_property = property;
            m_session = session;
            m_isRefreshing = isRefreshing;

            style.marginBottom = 4;
            var label = new Label(caption);
            label.AddToClassList("manip-field-label");
            Add(label);

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            foreach (var text in new[] { "Color", "Start", "Length", "Delay" })
            {
                var title = new Label(text);
                title.style.width = CellWidth;
                title.style.marginRight = 2;
                header.Add(title);
            }
            Add(header);
            Add(m_rows);

            m_add = new Button(AddEntry) { text = "+ color" };
            m_add.style.alignSelf = Align.FlexStart;
            Add(m_add);
        }

        /// <summary>Rebuilds every row from the current values.</summary>
        public void Rebuild()
        {
            m_rows.Clear();
            var list = CurrentList();
            if (list == null)
                return;

            for (int i = 0; i < list.Count; i++)
                m_rows.Add(BuildRow(list[i], i));

            m_add.SetEnabled(list.Count < PaletteAnimation.MaxCount);
            if (m_selected >= list.Count)
                Select(-1);
        }

        void Select(int index)
        {
            if (index == m_selected)
                return;

            m_selected = index;
            for (int i = 0; i < m_rows.childCount; i++)
                m_rows[i].style.backgroundColor = i == index ? new StyleColor(new UnityEngine.Color(1f, 0.9f, 0.2f, 0.18f)) : new StyleColor(StyleKeyword.Null);
            SelectionChanged?.Invoke(index);
        }

        VisualElement BuildRow(PaletteAnimation entry, int index)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };

            row.Add(Cell(entry.Color, "Color in the base palette", (e, v) => { e.Color = v; return e; }, index));
            row.Add(Cell(entry.Start, "First color in the animation palette", (e, v) => { e.Start = v; return e; }, index));
            row.Add(Cell(entry.Length, "Number of colors in the animation area", (e, v) => { e.Length = v; return e; }, index));
            row.Add(Cell(entry.Delay, "Ticks between two color changes", (e, v) => { e.Delay = v; return e; }, index));
            row.Add(new Button(() => RemoveEntry(index)) { text = "–", tooltip = "Remove color" });
            foreach (var child in row.Children())
                child.RegisterCallback<FocusInEvent>(_ => Select(index));
            if (index == m_selected)
                row.style.backgroundColor = new StyleColor(new UnityEngine.Color(1f, 0.9f, 0.2f, 0.18f));
            return row;
        }

        IntegerField Cell(int value, string tooltip, Func<PaletteAnimation, int, PaletteAnimation> assign, int index)
        {
            var field = new IntegerField { tooltip = tooltip };
            field.SetValueWithoutNotify(value);
            field.style.width = CellWidth;
            field.style.marginRight = 2;
            field.RegisterValueChangedCallback(evt =>
            {
                var list = CurrentList();
                if (list != null && index < list.Count)
                    Write(index, assign(list[index], evt.newValue));
            });
            return field;
        }

        List<PaletteAnimation> CurrentList()
        {
            var session = m_session();
            return session == null ? null : (List<PaletteAnimation>)m_property.GetValue(session.Current);
        }

        bool CanEdit(out EditSession<AcknexAsset> session)
        {
            session = m_session();
            return !m_isRefreshing() && session != null && session.IsEditing;
        }

        void Write(int index, PaletteAnimation value)
        {
            if (!CanEdit(out var session))
                return;

            var list = CurrentList();
            if (index >= list.Count || list[index].Equals(value))
                return;

            session.NotifyEditing();
            list[index] = value;
            session.NotifyEdited();
        }

        void AddEntry()
        {
            if (!CanEdit(out var session))
                return;

            var list = CurrentList();
            if (list.Count >= PaletteAnimation.MaxCount)
                return;

            session.NotifyEditing();
            list.Add(new PaletteAnimation());
            session.NotifyEdited();
            Rebuild();
        }

        void RemoveEntry(int index)
        {
            if (!CanEdit(out var session))
                return;

            var list = CurrentList();
            if (index >= list.Count)
                return;

            session.NotifyEditing();
            list.RemoveAt(index);
            session.NotifyEdited();
            Rebuild();
        }
    }
}
