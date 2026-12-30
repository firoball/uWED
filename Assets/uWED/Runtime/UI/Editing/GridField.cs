using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Editor of a list property laid out as a grid (see PropertyGridAttribute): one cell per entry, rows
    /// and columns taken from two int properties of the object. float and int entries get a number field,
    /// bool entries a toggle, asset reference entries a picker; any other entry is shown as a disabled
    /// text. Reads and writes the current object of the session. A derived grid changes the layout with
    /// BuildRow and the cells with BuildEditor.
    /// </summary>
    public class GridField : VisualElement
    {
        const float CellWidth = 52f;
        const float ReferenceCellWidth = 180f;
        const string EmptyCell = "–";

        readonly PropertyInfo m_property;
        readonly PropertyGridAttribute m_grid;
        readonly Func<IEditSession> m_session;
        readonly Func<bool> m_isRefreshing;
        readonly Func<Type, IAssetReferenceField> m_createReference;
        readonly VisualElement m_cells = new();
        readonly Dictionary<int, Action<object>> m_setters = new();
        readonly Dictionary<int, Action<object>> m_displays = new();
        int m_rows = -1;
        int m_builtCount = -1;
        bool m_hasCells;

        /// <summary>Creates the editor of property, captioned caption. session gives the session to edit
        /// (null while unbound), isRefreshing tells whether the host is currently loading its fields, and
        /// createReference makes the picker for asset entries (without it they are shown disabled).</summary>
        public GridField(PropertyInfo property, PropertyGridAttribute grid, string caption,
            Func<IEditSession> session, Func<bool> isRefreshing, Func<Type, IAssetReferenceField> createReference = null)
        {
            m_property = property;
            m_grid = grid;
            m_session = session;
            m_isRefreshing = isRefreshing;
            m_createReference = createReference;

            style.marginBottom = 4;
            var label = new Label(caption);
            label.AddToClassList("manip-field-label");
            Add(label);
            Add(m_cells);
        }

        /// <summary>The session to edit, or null.</summary>
        protected IEditSession Session => m_session();

        /// <summary>True while the host loads its fields.</summary>
        protected bool IsRefreshing => m_isRefreshing();

        /// <summary>Number of columns of the built cells.</summary>
        protected int Columns { get; private set; } = -1;

        /// <summary>The list of the session's current object.</summary>
        protected IList CurrentList => (IList)m_property.GetValue(Session.CurrentAsset);

        /// <summary>Registers with session the properties the grid writes besides its list, so Apply writes
        /// them back. Called whenever a session is bound.</summary>
        public virtual void TrackProperties(IEditSession session) { }

        /// <summary>Loads the current values into the existing cells; builds the cells again if the shape
        /// or the number of entries changed or there are no cells yet.</summary>
        public void Refresh()
        {
            if (Session == null || !m_hasCells)
            {
                Rebuild();
                return;
            }

            var list = CurrentList;
            if (list.Count != m_builtCount || ReadDimension(m_grid.Rows) != m_rows || ReadDimension(m_grid.Columns) != Columns)
            {
                Rebuild();
                return;
            }

            foreach (var setter in m_setters)
                setter.Value(list[setter.Key]);

            foreach (var display in m_displays)
                display.Value(display.Key < list.Count ? list[display.Key] : null);

            OnRefreshed();
        }

        /// <summary>Rebuilds every cell from the current values.</summary>
        public void Rebuild()
        {
            m_cells.Clear();
            m_setters.Clear();
            m_displays.Clear();
            OnClearing();
            m_hasCells = false;
            if (Session == null)
                return;

            m_rows = ReadDimension(m_grid.Rows);
            Columns = ReadDimension(m_grid.Columns);

            var list = CurrentList;
            m_builtCount = list.Count;
            m_hasCells = true;
            Type itemType = list.GetType().IsGenericType ? list.GetType().GetGenericArguments()[0] : typeof(object);

            for (int row = 0; row < m_rows; row++)
                m_cells.Add(BuildRow(list, itemType, row));
        }

        /// <summary>Rebuilds the cells if the grid's rows or columns changed, else leaves them (and the
        /// focused cell) alone.</summary>
        public void RebuildIfShapeChanged()
        {
            if (Session == null)
                return;

            if (ReadDimension(m_grid.Rows) != m_rows || ReadDimension(m_grid.Columns) != Columns)
                Rebuild();
        }

        /// <summary>Called when the cells are removed.</summary>
        protected virtual void OnClearing() { }

        /// <summary>Called after the existing cells were reloaded.</summary>
        protected virtual void OnRefreshed() { }

        /// <summary>The element showing one row of the grid.</summary>
        protected virtual VisualElement BuildRow(IList list, Type itemType, int row)
        {
            var element = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };
            for (int column = 0; column < Columns; column++)
                element.Add(BuildCell(list, itemType, row * Columns + column));
            return element;
        }

        /// <summary>The sized cell of the entry at index.</summary>
        protected VisualElement BuildCell(IList list, Type itemType, int index)
        {
            var cell = BuildEditor(list, itemType, index, out float width);
            cell.style.width = width;
            cell.style.marginRight = 2;
            return cell;
        }

        /// <summary>The editor of the entry at index and the width of its cell. index can lie beyond the
        /// end of the list, which gives an empty, disabled cell.</summary>
        protected virtual VisualElement BuildEditor(IList list, Type itemType, int index, out float width)
        {
            width = CellWidth;
            if (index >= list.Count)
                return BuildDisabledCell(null);

            if (itemType == typeof(float))
                return BuildValueCell(new FloatField(), list, index);
            if (itemType == typeof(int))
                return BuildValueCell(new IntegerField(), list, index);
            if (itemType == typeof(bool))
                return BuildValueCell(new Toggle(), list, index);

            if (typeof(NamedAsset).IsAssignableFrom(itemType))
            {
                var field = m_createReference?.Invoke(itemType);
                if (field != null)
                {
                    width = ReferenceCellWidth;
                    field.SetValue(list[index] as NamedAsset);
                    field.ValueChanged += value =>
                    {
                        Write(index, value);
                        if (m_displays.TryGetValue(index, out var display))
                            display(value);
                    };
                    m_setters[index] = value => field.SetValue(value as NamedAsset);
                    return (VisualElement)field;
                }
            }

            return BuildDisabledCell(list[index]);
        }

        /// <summary>Registers show to run with the entry at index whenever it is reloaded, and for asset
        /// entries also when the user picks another asset.</summary>
        protected void AddDisplay(int index, Action<object> show)
        {
            m_displays.TryGetValue(index, out var existing);
            m_displays[index] = existing + show;
        }

        VisualElement BuildValueCell<TValue>(BaseField<TValue> field, IList list, int index)
        {
            field.SetValueWithoutNotify((TValue)list[index]);
            field.RegisterValueChangedCallback(evt => Write(index, evt.newValue));
            m_setters[index] = value => field.SetValueWithoutNotify((TValue)value);
            return field;
        }

        static VisualElement BuildDisabledCell(object value)
        {
            string text = value == null || (value is UnityEngine.Object unityObject && unityObject == null) ? EmptyCell : value.ToString();
            var field = new TextField { value = text, tooltip = "Not editable yet" };
            field.SetEnabled(false);
            return field;
        }

        void Write(int index, object value)
        {
            var session = Session;
            if (IsRefreshing || session == null || !session.IsEditing)
                return;

            var list = CurrentList;
            if (index >= list.Count || Equals(list[index], value))
                return;

            session.NotifyEditing();
            list[index] = value;
            session.NotifyEdited();
        }

        int ReadDimension(string propertyName)
        {
            if (propertyName == null)
                return 1;

            var current = Session.CurrentAsset;
            var property = current.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            return property == null ? 1 : Mathf.Max(1, Convert.ToInt32(property.GetValue(current)));
        }
    }
}
