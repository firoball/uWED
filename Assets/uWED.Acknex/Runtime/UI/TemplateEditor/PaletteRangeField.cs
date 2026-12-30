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
    /// Editor of a list of PaletteRange entries: one row per range with its first color index and color
    /// count, a button removing the row and a button appending a range. Reads and writes the session's
    /// Current Template.
    /// </summary>
    internal class PaletteRangeField : VisualElement
    {
        const float CellWidth = 70f;

        readonly PropertyInfo m_property;
        readonly Func<EditSession<AcknexAsset>> m_session;
        readonly Func<bool> m_isRefreshing;
        readonly VisualElement m_rows = new();
        int m_selected = -1;

        /// <summary>Raised when a different range row becomes the selected one (-1 for none).</summary>
        public event Action<int> SelectionChanged;

        /// <summary>Index of the selected range, -1 for none. A row is selected by focusing one of its fields.</summary>
        public int Selected => m_selected;

        /// <summary>Creates the editor of property, captioned caption. session gives the session to edit
        /// (null while unbound) and isRefreshing tells whether the host is currently loading its fields.</summary>
        public PaletteRangeField(PropertyInfo property, string caption, Func<EditSession<AcknexAsset>> session, Func<bool> isRefreshing)
        {
            m_property = property;
            m_session = session;
            m_isRefreshing = isRefreshing;

            style.marginBottom = 4;
            var label = new Label(caption);
            label.AddToClassList("manip-field-label");
            Add(label);
            Add(m_rows);

            var add = new Button(AddRange) { text = "+ range" };
            add.style.alignSelf = Align.FlexStart;
            Add(add);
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

            if (m_selected >= list.Count)
                Select(-1);
        }

        /// <summary>Deselects the selected range, if any.</summary>
        public void ClearSelection() => Select(-1);

        void Select(int index)
        {
            if (index == m_selected)
                return;

            m_selected = index;
            for (int i = 0; i < m_rows.childCount; i++)
                m_rows[i].style.backgroundColor = i == index ? new StyleColor(new UnityEngine.Color(1f, 0.9f, 0.2f, 0.18f)) : new StyleColor(StyleKeyword.Null);
            SelectionChanged?.Invoke(index);
        }

        VisualElement BuildRow(PaletteRange range, int index)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };

            var first = new IntegerField { tooltip = "First color index" };
            first.SetValueWithoutNotify(range.Index);
            first.RegisterValueChangedCallback(evt => Write(index, new PaletteRange(evt.newValue, CurrentList()[index].Count)));

            var count = new IntegerField { tooltip = "Number of colors" };
            count.SetValueWithoutNotify(range.Count);
            count.RegisterValueChangedCallback(evt => Write(index, new PaletteRange(CurrentList()[index].Index, evt.newValue)));

            var remove = new Button(() => RemoveRange(index)) { text = "–", tooltip = "Remove range" };

            foreach (var element in new VisualElement[] { first, count })
            {
                element.style.width = CellWidth;
                element.style.marginRight = 2;
                element.RegisterCallback<FocusInEvent>(_ => Select(index));
                row.Add(element);
            }
            if (index == m_selected)
                row.style.backgroundColor = new StyleColor(new UnityEngine.Color(1f, 0.9f, 0.2f, 0.18f));
            row.Add(remove);
            return row;
        }

        List<PaletteRange> CurrentList()
        {
            var session = m_session();
            return session == null ? null : (List<PaletteRange>)m_property.GetValue(session.Current);
        }

        bool CanEdit(out EditSession<AcknexAsset> session)
        {
            session = m_session();
            return !m_isRefreshing() && session != null && session.IsEditing;
        }

        void Write(int index, PaletteRange value)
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

        void AddRange()
        {
            if (!CanEdit(out var session))
                return;

            session.NotifyEditing();
            CurrentList().Add(new PaletteRange(0, 0));
            session.NotifyEdited();
            Rebuild();
        }

        void RemoveRange(int index)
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
