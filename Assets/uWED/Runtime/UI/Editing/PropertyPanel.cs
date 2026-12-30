using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Field panel for a list of public read/write properties of an asset type, one field per property
    /// chosen by its type: float and int (NumberStepperField), string (sanitized with NameSanitizer unless
    /// marked with PropertyFileAttribute), enum, bool (a toggle), asset references (see
    /// CreateReferenceField) and lists marked with PropertyGridAttribute (see CreateGridField). Reads and writes the current object of the bound edit session and changes it
    /// only while the session is editing. A derived panel adds further field types with BuildField. The
    /// field rows use the manip-* classes of ManipulatorBase.uss, which a host outside a Manipulator must
    /// load itself.
    /// </summary>
    public class PropertyPanel : VisualElement
    {
        const string NoteClass = "manip-asset-note";
        const string ButtonClass = "manip-asset-button";
        const float ColumnMinWidth = 260f;

        readonly List<Action> m_refreshers = new();
        readonly List<PropertyInfo> m_properties = new();
        readonly List<PropertyInfo> m_boolProperties = new();
        readonly List<NumberStepperField> m_floatSteppers = new();
        readonly List<NumberStepperField> m_integerSteppers = new();
        readonly List<IAssetReferenceField> m_references = new();
        readonly List<GridField> m_grids = new();
        readonly IReadOnlyDictionary<string, string> m_labels;
        readonly bool m_plainIntegers;

        /// <summary>The bound session, or null.</summary>
        protected IEditSession Session { get; private set; }

        /// <summary>True while the fields load their values.</summary>
        protected bool IsRefreshing { get; private set; }

        /// <summary>The properties with a field. The panel's children correspond to them in order, unless a
        /// clear button or further elements were inserted.</summary>
        protected IReadOnlyList<PropertyInfo> Properties => m_properties;

        /// <summary>The steppers of the int properties. They step by 1; a host that applies its own step to
        /// steppers can use this list to exclude them.</summary>
        public IReadOnlyList<NumberStepperField> IntegerSteppers => m_integerSteppers;

        /// <summary>Builds the panel of group for assetType.</summary>
        public PropertyPanel(Type assetType, PropertyGroup group)
            : this(assetType, group.Properties, group.Columns, group.ClearAllButton, group.Placeholders, group.Note, group.Labels, group.PlainIntegers)
        {
        }

        /// <summary>Builds one field for each named property of assetType, in the given order. Names that
        /// don't resolve to a supported property are logged and skipped. With columns above 1 the fields flow
        /// in that many columns. With clearAllButton a button above the fields sets every bool property of
        /// the panel to false. Each name in placeholders is shown as a disabled row without a property behind
        /// it, and note as a muted text below the fields. labels replaces the caption of the properties it
        /// names, which is otherwise the property name.</summary>
        public PropertyPanel(Type assetType, IReadOnlyList<string> propertyNames, int columns = 1, bool clearAllButton = false,
            IReadOnlyList<string> placeholders = null, string note = null, IReadOnlyDictionary<string, string> labels = null,
            bool plainIntegers = false)
        {
            UwedControlStyles.ApplyTo(this);
            m_labels = labels;
            m_plainIntegers = plainIntegers;
            if (columns > 1)
            {
                style.flexDirection = FlexDirection.Row;
                style.flexWrap = Wrap.Wrap;
            }

            foreach (var propertyName in propertyNames)
            {
                var info = assetType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (info == null || !info.CanRead || !info.CanWrite)
                {
                    Debug.LogWarning($"PropertyPanel: {assetType.Name} has no public read/write property '{propertyName}'.");
                    continue;
                }

                var element = BuildField(info);
                if (element == null)
                {
                    Debug.LogWarning($"PropertyPanel: property '{propertyName}' has unsupported type {info.PropertyType.Name}.");
                    continue;
                }

                if (columns > 1)
                {
                    element.style.width = Length.Percent(100f / columns);
                    if (info.PropertyType != typeof(bool))
                        element.style.minWidth = ColumnMinWidth;
                }

                Add(element);
                m_properties.Add(info);
                if (info.PropertyType == typeof(bool))
                    m_boolProperties.Add(info);
            }

            if (placeholders != null)
            {
                foreach (var placeholder in placeholders)
                {
                    var row = BuildPlaceholderRow(placeholder);
                    if (columns > 1)
                        row.style.width = Length.Percent(100f / columns);
                    Add(row);
                }
            }

            if (!string.IsNullOrEmpty(note))
                Add(BuildNote(note));

            if (clearAllButton)
                Insert(0, BuildClearAllButton());
        }

        /// <summary>Shows and edits the asset of session (null unbinds). Registers this panel's properties
        /// with the session so Apply writes them back.</summary>
        public void Bind(IEditSession session)
        {
            if (Session != null)
            {
                Session.StateChanged -= Refresh;
                Session.Edited -= HandleEdited;
            }

            Session = session;
            if (Session == null)
                return;

            foreach (var property in m_properties)
                Session.Track(property);
            foreach (var grid in m_grids)
                grid.TrackProperties(Session);

            foreach (var reference in m_references)
                reference.SetExcluded(Session.OriginalAsset as NamedAsset);

            Session.StateChanged += Refresh;
            Session.Edited += HandleEdited;
            Refresh();
        }

        /// <summary>Sets the step of the float fields. Integer fields always step by 1.</summary>
        public void SetStep(float step)
        {
            foreach (var stepper in m_floatSteppers)
                stepper.Step = step;
        }

        /// <summary>Reloads every field from the session's current object without raising change events.</summary>
        public void Refresh()
        {
            if (Session == null)
                return;

            IsRefreshing = true;
            foreach (var refresh in m_refreshers)
                refresh();
            IsRefreshing = false;

            OnRefreshed();
        }

        /// <summary>Called after the fields were reloaded.</summary>
        protected virtual void OnRefreshed() { }

        /// <summary>Called after a field changed the current object.</summary>
        protected virtual void OnEdited() { }

        // A change of one field can change the shape of a grid, also one in another panel.
        void HandleEdited()
        {
            foreach (var grid in m_grids)
                grid.RebuildIfShapeChanged();

            OnEdited();
        }

        /// <summary>Registers refresh to run whenever the fields are reloaded.</summary>
        protected void AddRefresher(Action refresh) => m_refreshers.Add(refresh);

        /// <summary>The caption of the property.</summary>
        protected string LabelOf(PropertyInfo info) => m_labels != null && m_labels.TryGetValue(info.Name, out var label) ? label : info.Name;

        /// <summary>The field of the property, or null if its type is not supported.</summary>
        protected virtual VisualElement BuildField(PropertyInfo info)
        {
            Type type = info.PropertyType;
            if (type == typeof(bool)) return BuildToggle(info);
            if (type == typeof(float)) return BuildNumberRow(info, isInteger: false);
            if (type == typeof(int)) return BuildNumberRow(info, isInteger: true);
            if (type == typeof(string)) return BuildTextRow(info);
            if (type.IsEnum) return BuildRow(info, new EnumField((Enum)Activator.CreateInstance(type)));
            if (typeof(NamedAsset).IsAssignableFrom(type)) return BuildReference(info);
            if (typeof(IList).IsAssignableFrom(type) && info.GetCustomAttribute<PropertyGridAttribute>() != null) return BuildGrid(info);
            return null;
        }

        /// <summary>The picker for a property referencing an asset of assetType; null if the panel offers
        /// none.</summary>
        protected virtual IAssetReferenceField CreateReferenceField(Type assetType) => null;

        /// <summary>The editor of a list property marked with PropertyGridAttribute.</summary>
        protected virtual GridField CreateGridField(PropertyInfo info, PropertyGridAttribute grid)
            => new GridField(info, grid, LabelOf(info), () => Session, () => IsRefreshing, CreateReferenceField);

        /// <summary>Called when a reference field was built for the property.</summary>
        protected virtual void OnReferenceAdded(PropertyInfo info) { }

        /// <summary>Called when the reference field of the property shows value.</summary>
        protected virtual void OnReferenceShown(PropertyInfo info, NamedAsset value) { }

        /// <summary>Writes value to the property of the current object. Returns false, without writing, while
        /// the fields load or the session is not editing.</summary>
        protected bool Write(PropertyInfo info, object value)
        {
            if (IsRefreshing || Session == null || !Session.IsEditing)
                return false;

            Session.NotifyEditing();
            info.SetValue(Session.CurrentAsset, value);
            Session.NotifyEdited();
            return true;
        }

        /// <summary>The value of the property of the current object; an empty string for a null string.</summary>
        protected TValue ReadValue<TValue>(PropertyInfo info)
        {
            object value = info.GetValue(Session.CurrentAsset);
            if (value == null)
                return typeof(TValue) == typeof(string) ? (TValue)(object)string.Empty : default;

            return (TValue)value;
        }

        /// <summary>A row with a caption in front of field.</summary>
        protected static VisualElement BuildLabeledRow(string labelText, VisualElement field)
        {
            var row = new VisualElement();
            row.AddToClassList("manip-field-row");

            var label = new Label(labelText);
            label.AddToClassList("manip-field-label");
            row.Add(label);

            field.style.flexGrow = 1;
            row.Add(field);
            return row;
        }

        static VisualElement BuildPlaceholderRow(string name)
        {
            var field = new TextField { value = "–", tooltip = "Not editable yet" };
            field.SetEnabled(false);
            return BuildLabeledRow(name, field);
        }

        static Label BuildNote(string text)
        {
            var note = new Label(text);
            note.AddToClassList(NoteClass);
            note.style.width = Length.Percent(100);
            note.style.marginTop = 4;
            note.style.whiteSpace = WhiteSpace.Normal;
            return note;
        }

        VisualElement BuildClearAllButton()
        {
            var row = new VisualElement();
            row.style.width = Length.Percent(100);
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 4;

            var button = new Button(ClearAllBools) { text = "Clear all" };
            button.AddToClassList(ButtonClass);
            row.Add(button);
            return row;
        }

        void ClearAllBools()
        {
            if (Session == null || !Session.IsEditing)
                return;

            bool changed = false;
            foreach (var property in m_boolProperties)
            {
                if (!(bool)property.GetValue(Session.CurrentAsset))
                    continue;

                Session.NotifyEditing();
                property.SetValue(Session.CurrentAsset, false);
                changed = true;
            }

            if (!changed)
                return;

            Session.NotifyEdited();
            Refresh();
        }

        VisualElement BuildGrid(PropertyInfo info)
        {
            var grid = CreateGridField(info, info.GetCustomAttribute<PropertyGridAttribute>());
            m_grids.Add(grid);
            m_refreshers.Add(grid.Refresh);
            return grid;
        }

        VisualElement BuildReference(PropertyInfo info)
        {
            var field = CreateReferenceField(info.PropertyType);
            if (field == null)
                return null;

            OnReferenceAdded(info);
            field.ValueChanged += value =>
            {
                if (Write(info, value))
                    OnReferenceShown(info, value);
            };

            m_references.Add(field);
            m_refreshers.Add(() =>
            {
                var value = (NamedAsset)info.GetValue(Session.CurrentAsset);
                field.SetValue(value);
                OnReferenceShown(info, value);
            });
            return BuildLabeledRow(LabelOf(info), (VisualElement)field);
        }

        VisualElement BuildToggle(PropertyInfo info)
        {
            var toggle = new Toggle { text = LabelOf(info) };
            Wire(info, toggle);
            return toggle;
        }

        VisualElement BuildRow<TValue>(PropertyInfo info, BaseField<TValue> field)
        {
            var row = BuildLabeledRow(LabelOf(info), field);
            Wire(info, field);
            return row;
        }

        // A float property's step is set through SetStep; an int property always steps by 1.
        VisualElement BuildNumberRow(PropertyInfo info, bool isInteger)
        {
            if (isInteger && m_plainIntegers)
                return BuildRow(info, new IntegerField());

            var stepper = new NumberStepperField();
            if (isInteger)
            {
                stepper.Step = 1f;
                m_integerSteppers.Add(stepper);
            }
            else
            {
                m_floatSteppers.Add(stepper);
            }

            stepper.ValueChanged += value =>
            {
                if (!Write(info, isInteger ? Mathf.RoundToInt(value) : (object)value))
                    return;

                // The property may have corrected the value (e.g. a minimum); show what it holds.
                float actual = Convert.ToSingle(info.GetValue(Session.CurrentAsset));
                if (!Mathf.Approximately(actual, value))
                {
                    IsRefreshing = true;
                    stepper.Value = actual;
                    IsRefreshing = false;
                }
            };

            m_refreshers.Add(() => stepper.Value = Convert.ToSingle(info.GetValue(Session.CurrentAsset)));
            return BuildLabeledRow(LabelOf(info), stepper);
        }

        VisualElement BuildTextRow(PropertyInfo info)
        {
            bool isFile = info.GetCustomAttribute<PropertyFileAttribute>() != null;
            var field = new TextField();
            field.RegisterValueChangedCallback(evt =>
            {
                string sanitized = isFile ? evt.newValue : NameSanitizer.Sanitize(evt.newValue);
                if (sanitized != evt.newValue)
                    field.SetValueWithoutNotify(sanitized);

                if (Session == null || !Session.IsEditing || sanitized == ReadValue<string>(info))
                    return;

                Write(info, sanitized);
            });

            m_refreshers.Add(() => field.SetValueWithoutNotify(ReadValue<string>(info)));
            return BuildLabeledRow(LabelOf(info), field);
        }

        void Wire<TValue>(PropertyInfo info, BaseField<TValue> field)
        {
            field.RegisterValueChangedCallback(evt => Write(info, evt.newValue));
            m_refreshers.Add(() => field.SetValueWithoutNotify(ReadValue<TValue>(info)));
        }
    }
}
