using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Editor of a list property laid out as a grid (see TemplateGridAttribute): one cell per entry, rows
    /// and columns taken from two int properties of the Template. float entries get a number field, bool
    /// entries a toggle, Template reference entries a reference picker; any other entry type is shown as a
    /// disabled text. Reads and writes the session's Current Template.
    /// </summary>
    internal class GridField : VisualElement
    {
        const float CellWidth = 52f;
        const float ReferenceCellWidth = 180f;
        const float ThumbnailSize = 96f;
        const float SummarySize = 24f;
        const string EmptyCell = "–";

        readonly PropertyInfo m_property;
        readonly TemplateGridAttribute m_grid;
        readonly Func<TemplateEditSession> m_session;
        readonly Func<bool> m_isRefreshing;
        readonly VisualElement m_cells = new();
        readonly Dictionary<int, bool> m_open = new();
        readonly Dictionary<int, BitmapThumbnail> m_summaries = new();
        readonly Dictionary<int, BitmapThumbnail> m_thumbnails = new();
        readonly Dictionary<int, Action<object>> m_setters = new();
        readonly Dictionary<int, Action<bool>> m_mirrorSetters = new();
        int m_rows = -1;
        int m_columns = -1;
        int m_builtCount = -1;
        bool m_hasCells;

        /// <summary>Creates the editor of property, captioned caption. session gives the session to edit
        /// (null while unbound) and isRefreshing tells whether the host is currently loading its fields.</summary>
        public GridField(PropertyInfo property, TemplateGridAttribute grid, string caption,
            Func<TemplateEditSession> session, Func<bool> isRefreshing)
        {
            m_property = property;
            m_grid = grid;
            m_session = session;
            m_isRefreshing = isRefreshing;

            style.marginBottom = 4;
            var label = new Label(caption);
            label.AddToClassList("manip-field-label");
            Add(label);
            Add(m_cells);
        }

        /// <summary>Loads the current values into the existing cells; builds the cells again if the shape
        /// or the number of entries changed or there are no cells yet.</summary>
        public void Refresh()
        {
            var session = m_session();
            if (session == null || !m_hasCells)
            {
                Rebuild();
                return;
            }

            var list = (IList)m_property.GetValue(session.Current);
            int rows = ReadDimension(session, m_grid.Rows);
            int columns = ReadDimension(session, m_grid.Columns);
            if (list.Count != m_builtCount || rows != m_rows || columns != m_columns)
            {
                Rebuild();
                return;
            }

            foreach (var setter in m_setters)
                setter.Value(list[setter.Key]);

            foreach (var summary in m_summaries)
                summary.Value.SetBitmap(summary.Key < list.Count ? list[summary.Key] as BitmapAsset : null);

            if (m_mirrorSetters.Count > 0 && session.Current is TextureTemplate texture)
            {
                foreach (var setter in m_mirrorSetters)
                    setter.Value(setter.Key < texture.Mirror.Count && texture.Mirror[setter.Key]);
            }
        }

        /// <summary>Rebuilds every cell from the current values.</summary>
        public void Rebuild()
        {
            var session = m_session();
            m_cells.Clear();
            m_setters.Clear();
            m_mirrorSetters.Clear();
            m_hasCells = false;
            if (session == null)
                return;

            m_rows = ReadDimension(session, m_grid.Rows);
            m_columns = ReadDimension(session, m_grid.Columns);

            var list = (IList)m_property.GetValue(session.Current);
            m_builtCount = list.Count;
            m_hasCells = true;
            Type itemType = list.GetType().IsGenericType ? list.GetType().GetGenericArguments()[0] : typeof(object);

            m_summaries.Clear();
            m_thumbnails.Clear();
            bool foldable = typeof(BitmapAsset).IsAssignableFrom(itemType);
            for (int row = 0; row < m_rows; row++)
            {
                if (foldable)
                {
                    m_cells.Add(BuildSide(list, itemType, row));
                    continue;
                }

                var rowElement = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };
                for (int column = 0; column < m_columns; column++)
                    rowElement.Add(BuildCell(list, itemType, row * m_columns + column));
                m_cells.Add(rowElement);
            }
        }

        // One row of bitmaps as a foldable section: folded it shows a strip of small images, unfolded the
        // cells with large images.
        VisualElement BuildSide(IList list, Type itemType, int row)
        {
            var section = new VisualElement { style = { marginBottom = 2 } };

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, minHeight = 28, paddingLeft = 4 } };
            header.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
            var arrow = new Label { style = { width = 14 } };
            header.Add(arrow);
            header.Add(new Label($"Side {row + 1}") { style = { unityFontStyleAndWeight = FontStyle.Bold, minWidth = 56 } });

            var summary = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexWrap = Wrap.Wrap } };
            var content = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginTop = 4 } };
            for (int column = 0; column < m_columns; column++)
            {
                int index = row * m_columns + column;
                var small = new BitmapThumbnail(SummarySize) { style = { marginRight = 2 } };
                if (index < list.Count)
                    small.SetBitmap(list[index] as BitmapAsset);
                m_summaries[index] = small;
                summary.Add(small);
            }
            header.Add(summary);

            // The cells of a side are built when it is first unfolded; all sides start folded.
            bool mirrored = false;
            bool built = false;

            void ApplyMirror(bool mirror)
            {
                mirrored = mirror;
                for (int column = 0; column < m_columns; column++)
                {
                    int index = row * m_columns + column;
                    if (m_summaries.TryGetValue(index, out var small))
                        small.SetMirror(mirror);
                    if (m_thumbnails.TryGetValue(index, out var large))
                        large.SetMirror(mirror);
                }
            }

            void BuildContent()
            {
                if (built)
                    return;

                built = true;
                var current = (IList)m_property.GetValue(m_session().Current);
                for (int column = 0; column < m_columns; column++)
                    content.Add(BuildCell(current, itemType, row * m_columns + column));

                ApplyMirror(mirrored);
            }

            var texture = m_session()?.Current as TextureTemplate;
            if (texture != null)
            {
                var mirrorToggle = new Toggle { text = "Mirror", style = { marginLeft = 8, marginRight = 4 } };
                mirrorToggle.style.flexShrink = 0;
                mirrorToggle.SetValueWithoutNotify(row < texture.Mirror.Count && texture.Mirror[row]);
                mirrorToggle.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
                mirrorToggle.RegisterValueChangedCallback(evt =>
                {
                    ApplyMirror(evt.newValue);
                    WriteMirror(row, evt.newValue);
                });
                header.Insert(2, mirrorToggle);
                ApplyMirror(mirrorToggle.value);
                m_mirrorSetters[row] = mirror =>
                {
                    mirrorToggle.SetValueWithoutNotify(mirror);
                    ApplyMirror(mirror);
                };
            }

            bool open = m_open.TryGetValue(row, out var stored) && stored;
            if (open)
                BuildContent();

            void Apply()
            {
                if (open)
                    BuildContent();

                arrow.text = open ? "\u25BC" : "\u25B6";
                content.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                summary.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            }

            header.RegisterCallback<ClickEvent>(_ =>
            {
                open = !open;
                m_open[row] = open;
                Apply();
            });
            Apply();

            section.Add(header);
            section.Add(content);
            return section;
        }

        /// <summary>Rebuilds the cells if the grid's rows or columns changed, else leaves them (and the
        /// focused cell) alone.</summary>
        public void RebuildIfShapeChanged()
        {
            var session = m_session();
            if (session == null)
                return;

            if (ReadDimension(session, m_grid.Rows) != m_rows || ReadDimension(session, m_grid.Columns) != m_columns)
                Rebuild();
        }

        VisualElement BuildCell(IList list, Type itemType, int index)
        {
            VisualElement cell;
            float width = CellWidth;
            if (index >= list.Count)
            {
                cell = BuildDisabledCell(null);
            }
            else if (itemType == typeof(float))
            {
                var field = new FloatField();
                field.SetValueWithoutNotify((float)list[index]);
                field.RegisterValueChangedCallback(evt => Write(index, evt.newValue));
                m_setters[index] = value => field.SetValueWithoutNotify((float)value);
                cell = field;
            }
            else if (itemType == typeof(bool))
            {
                var toggle = new Toggle();
                toggle.SetValueWithoutNotify((bool)list[index]);
                toggle.RegisterValueChangedCallback(evt => Write(index, evt.newValue));
                m_setters[index] = value => toggle.SetValueWithoutNotify((bool)value);
                cell = toggle;
            }
            else if (typeof(TemplateAsset).IsAssignableFrom(itemType))
            {
                var field = (ITemplateReferenceField)Activator.CreateInstance(typeof(TemplateReferenceField<>).MakeGenericType(itemType));
                field.SetValue(list[index] as TemplateAsset);
                field.ValueChanged += value => Write(index, value);
                m_setters[index] = value => field.SetValue(value as TemplateAsset);
                cell = (VisualElement)field;
                if (typeof(BitmapAsset).IsAssignableFrom(itemType))
                {
                    var thumbnail = new BitmapThumbnail(ThumbnailSize) { style = { marginBottom = 2 } };
                    m_thumbnails[index] = thumbnail;
                    thumbnail.SetBitmap(list[index] as BitmapAsset);
                    var setReference = m_setters[index];
                    m_setters[index] = value =>
                    {
                        setReference(value);
                        thumbnail.SetBitmap(value as BitmapAsset);
                        if (m_summaries.TryGetValue(index, out var small))
                            small.SetBitmap(value as BitmapAsset);
                    };
                    field.ValueChanged += value =>
                    {
                        thumbnail.SetBitmap(value as BitmapAsset);
                        if (m_summaries.TryGetValue(index, out var small))
                            small.SetBitmap(value as BitmapAsset);
                    };

                    var column = new VisualElement();
                    column.Add(new Label($"Cycle {index % Mathf.Max(1, m_columns) + 1}") { style = { marginBottom = 2 } });
                    column.Add(thumbnail);
                    column.Add(cell);
                    cell = column;
                }
                width = ReferenceCellWidth;
            }
            else
            {
                cell = BuildDisabledCell(list[index]);
            }

            cell.style.width = width;
            cell.style.marginRight = 2;
            return cell;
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
            var session = m_session();
            if (m_isRefreshing() || session == null || !session.IsEditing)
                return;

            var list = (IList)m_property.GetValue(session.Current);
            if (index >= list.Count || Equals(list[index], value))
                return;

            session.NotifyEditing();
            list[index] = value;
            session.NotifyEdited();
        }

        void WriteMirror(int side, bool value)
        {
            var session = m_session();
            if (m_isRefreshing() || session == null || !session.IsEditing)
                return;

            var texture = session.Current as TextureTemplate;
            if (texture == null || side >= texture.Mirror.Count || texture.Mirror[side] == value)
                return;

            session.NotifyEditing();
            texture.Mirror[side] = value;
            session.NotifyEdited();
        }

        static int ReadDimension(TemplateEditSession session, string propertyName)
        {
            if (propertyName == null)
                return 1;

            var property = session.Current.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            return property == null ? 1 : Mathf.Max(1, Convert.ToInt32(property.GetValue(session.Current)));
        }
    }
}
