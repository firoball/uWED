using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Acknex.Runtime.Model.Templates;
using PaletteRange = uWED.Acknex.Runtime.Model.Assets.PaletteRange;
using PaletteAnimation = uWED.Acknex.Runtime.Model.Assets.PaletteAnimation;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;
using PaletteAsset = uWED.Acknex.Runtime.Model.Assets.Palette;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Field panel for a given list of public Template properties, one field per property chosen by its
    /// type: float and int (NumberStepperField, like the Manipulators' numeric fields), string (sanitized
    /// live with NameSanitizer), enum and bool (a bool is a compact toggle). Reads and writes
    /// TemplateEditSession.Current, so it shows the original until the session is editing and then edits
    /// the working copy. Whether editing is allowed at all (locking, Edit/Apply buttons) is up to the host:
    /// the panel only applies a change while the session IsEditing. Free of UnityEditor, and styled with the
    /// shared manip-* classes (ManipulatorBase.uss) and the button class of AcknexManipulatorStyles, which a
    /// host outside a Manipulator must load itself.
    /// </summary>
    public class TemplatePropertyPanel : VisualElement
    {
        const float PreviewSize = 96f;

        readonly List<Action> m_refreshers = new();
        readonly List<PropertyInfo> m_properties = new();
        readonly List<PropertyInfo> m_boolProperties = new();
        readonly List<NumberStepperField> m_floatSteppers = new();
        readonly List<NumberStepperField> m_integerSteppers = new();
        readonly IReadOnlyDictionary<string, string> m_labels;
        readonly bool m_plainIntegers;
        PaletteRangeField m_rangeField;
        PaletteAnimationField m_animationField;
        readonly List<GridField> m_grids = new();
        readonly List<ITemplateReferenceField> m_references = new();
        readonly List<(string Name, string Caption, NameTextureSlot Card)> m_referencePreviews = new();
        readonly IReadOnlyList<IReadOnlyList<string>> m_previewRows;
        const float ColumnMinWidth = 260f;

        TemplateTextureView m_preview;
        SliderInt m_sideSelector;
        TextureSideSource m_sideSource;
        TextureTemplate m_sideTexture;
        BitmapRegionField m_bitmapField;
        PaletteStrip m_paletteStrip;
        TemplateEditSession m_session;
        bool m_refreshing;

        /// <summary>Builds one field for each named public read/write property of templateType, in the
        /// given order. Names that don't resolve to a supported property are logged and skipped. With
        /// columns above 1 the fields flow in that many columns. With clearAllButton a button above the
        /// fields sets every bool property of the panel to false. Each name in placeholders is shown as a
        /// disabled row without a property behind it, and note as a muted text below the fields. labels
        /// replaces the caption of the properties it names, which is otherwise the property name.</summary>
        public TemplatePropertyPanel(Type templateType, IReadOnlyList<string> propertyNames, int columns = 1, bool clearAllButton = false,
            IReadOnlyList<string> placeholders = null, string note = null, IReadOnlyDictionary<string, string> labels = null,
            IReadOnlyList<IReadOnlyList<string>> previewRows = null, bool plainIntegers = false)
        {
            m_labels = labels;
            m_plainIntegers = plainIntegers;
            m_previewRows = previewRows;
            if (columns > 1)
            {
                style.flexDirection = FlexDirection.Row;
                style.flexWrap = Wrap.Wrap;
            }

            foreach (var propertyName in propertyNames)
            {
                var info = templateType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (info == null || !info.CanRead || !info.CanWrite)
                {
                    Debug.LogWarning($"TemplatePropertyPanel: {templateType.Name} has no public read/write property '{propertyName}'.");
                    continue;
                }

                var element = BuildField(info);
                if (element == null)
                {
                    Debug.LogWarning($"TemplatePropertyPanel: property '{propertyName}' has unsupported type {info.PropertyType.Name}.");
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

            if (m_referencePreviews.Count > 0)
                Insert(0, BuildReferencePreviews());
        }

        /// <summary>Builds the panel of group for templateType (see the full constructor), plus the preview
        /// image above the fields if the group asks for it and the Template has one.</summary>
        public TemplatePropertyPanel(Type templateType, TemplatePropertyGroup group)
            : this(templateType, group.Properties, group.Columns, group.ClearAllButton, group.Placeholders, group.Note, group.Labels, group.PreviewRows, group.PlainIntegers)
        {
            if (group.ShowPreview && typeof(ITextureSource).IsAssignableFrom(templateType))
            {
                m_preview = new TemplateTextureView(PreviewSize) { style = { marginBottom = 6, alignSelf = Align.FlexStart } };
                if (templateType == typeof(TextureTemplate))
                {
                    m_sideSource = new TextureSideSource();
                    m_sideSelector = new SliderInt("Side", 1, 2) { showInputField = true, tooltip = "Side shown by the preview (display only)" };
                    m_sideSelector.style.width = 200;
                    m_sideSelector.labelElement.style.minWidth = 0;
                    m_sideSelector.labelElement.style.width = 36;
                    m_sideSelector.style.marginLeft = 8;
                    m_sideSelector.style.alignSelf = Align.FlexStart;
                    m_sideSelector.style.display = DisplayStyle.None;
                    m_sideSelector.RegisterValueChangedCallback(_ => ShowPreview());
                    RegisterCallback<DetachFromPanelEvent>(_ => m_sideSource.Unbind());

                    var previewRow = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                    previewRow.Add(m_preview);
                    previewRow.Add(m_sideSelector);
                    Insert(0, previewRow);
                }
                else
                {
                    Insert(0, m_preview);
                }
            }

            if (group.ShowBitmap && typeof(BitmapAsset).IsAssignableFrom(templateType))
            {
                m_bitmapField = new BitmapRegionField(() => m_session, Refresh);
                PlaceBitmapField();
            }

            if (group.ShowPalette && typeof(PaletteAsset).IsAssignableFrom(templateType))
            {
                m_paletteStrip = new PaletteStrip(() => m_session, Refresh);
                Insert(0, m_paletteStrip);
                if (m_rangeField != null)
                {
                    m_rangeField.SelectionChanged += index =>
                    {
                        m_paletteStrip.SetSelectedRange(index);
                        if (index >= 0)
                            m_animationField?.ClearSelection();
                    };
                }
                if (m_animationField != null)
                {
                    m_animationField.SelectionChanged += index =>
                    {
                        m_paletteStrip.SetSelectedColor(index);
                        if (index >= 0)
                            m_rangeField?.ClearSelection();
                    };
                }
            }
        }

        // The cutout preview sits beside the region fields (X, Y, Dx, Dy) of a bitmap, the view below all fields.
        void PlaceBitmapField()
        {
            if (HasRegionFields())
            {
                var fields = new VisualElement();
                fields.style.flexGrow = 1;
                for (int i = childCount - 1; i >= 0; i--)
                {
                    if (!IsRegionField(i))
                        continue;

                    var row = this[i];
                    row.RemoveFromHierarchy();
                    fields.Insert(0, row);
                }

                var top = new VisualElement();
                top.style.flexDirection = FlexDirection.Row;
                top.style.width = Length.Percent(100);
                top.style.marginTop = 4;
                m_bitmapField.Preview.style.marginRight = 8;
                top.Add(m_bitmapField.Preview);
                top.Add(fields);
                Add(top);
            }

            Add(m_bitmapField);
        }

        static readonly string[] RegionFields = { "X", "Y", "Dx", "Dy" };

        bool HasRegionFields()
        {
            foreach (var property in m_properties)
            {
                if (Array.IndexOf(RegionFields, property.Name) >= 0)
                    return true;
            }
            return false;
        }

        // Children of the panel correspond one to one, in order, to m_properties.
        bool IsRegionField(int childIndex)
        {
            return childIndex < m_properties.Count && Array.IndexOf(RegionFields, m_properties[childIndex].Name) >= 0;
        }

        /// <summary>Shows and edits session's Template (null unbinds). Registers this panel's properties with
        /// the session so Apply writes them back.</summary>
        public void Bind(TemplateEditSession session)
        {
            if (m_session != null)
            {
                m_session.StateChanged -= Refresh;
                m_session.Edited -= OnSessionEdited;
            }

            m_session = session;
            if (m_session == null)
                return;

            foreach (var property in m_properties)
                m_session.Track(property);

            foreach (var reference in m_references)
                reference.SetExcluded(m_session.Original);

            m_session.StateChanged += Refresh;
            m_session.Edited += OnSessionEdited;
            Refresh();
        }

        /// <summary>The steppers of the int properties. They step by 1; a host that applies its own step to
        /// steppers can use this list to exclude them.</summary>
        public IReadOnlyList<NumberStepperField> IntegerSteppers => m_integerSteppers;

        /// <summary>Sets the step of the float fields. Integer fields always step by 1.</summary>
        public void SetStep(float step)
        {
            foreach (var stepper in m_floatSteppers)
                stepper.Step = step;
        }

        /// <summary>Reloads every field from the session's current Template without raising change events.</summary>
        public void Refresh()
        {
            if (m_session == null)
                return;

            m_refreshing = true;
            foreach (var refresh in m_refreshers)
                refresh();
            m_refreshing = false;

            ShowPreview();
            m_bitmapField?.Refresh();
            m_paletteStrip?.Refresh();
        }

        // Side 1 is the Texture's own animation; another side is shown by the panel's side source. A Sky
        // Texture shows all sides at once, so it has no selector.
        void ShowPreview()
        {
            if (m_preview == null)
                return;

            ITextureSource source = m_session.Original as ITextureSource;
            var texture = source as TextureTemplate;
            if (m_sideSelector != null)
            {
                bool selectable = texture != null && texture.Sides > 1 && !texture.Sky;
                m_sideSelector.style.display = selectable ? DisplayStyle.Flex : DisplayStyle.None;
                int side = 0;
                if (selectable)
                {
                    int current = texture == m_sideTexture ? m_sideSelector.value : 1;
                    m_sideSelector.highValue = texture.Sides;
                    m_sideSelector.SetValueWithoutNotify(Mathf.Clamp(current, 1, texture.Sides));
                    side = m_sideSelector.value - 1;
                }

                m_sideTexture = texture;
                if (side > 0)
                {
                    m_sideSource.Bind(texture, side);
                    source = m_sideSource;
                }
                else
                {
                    m_sideSource.Unbind();
                }
            }

            m_preview.Show(source);
        }

        // A change of one field can change the shape of a grid (e.g. Sides, Cycles), also in another panel.
        void OnSessionEdited()
        {
            foreach (var grid in m_grids)
                grid.RebuildIfShapeChanged();

            m_bitmapField?.Refresh();
            m_paletteStrip?.Refresh();
        }

        string LabelOf(PropertyInfo info) => m_labels != null && m_labels.TryGetValue(info.Name, out var label) ? label : info.Name;

        VisualElement BuildField(PropertyInfo info)
        {
            Type type = info.PropertyType;
            if (type == typeof(bool)) return BuildToggle(info);
            if (type == typeof(float)) return BuildNumberRow(info, isInteger: false);
            if (type == typeof(int)) return BuildNumberRow(info, isInteger: true);
            if (type == typeof(string) && info.GetCustomAttribute<TemplatePaletteSourceAttribute>() != null)
                return BuildPaletteSource(info);
            if (type == typeof(string)) return BuildTextRow(info);
            if (type.IsEnum) return BuildRow(info, new EnumField((Enum)Activator.CreateInstance(type)));
            if (type == typeof(List<PaletteRange>))
                return BuildRanges(info);
            if (type == typeof(List<PaletteAnimation>))
                return BuildAnimations(info);
            if (typeof(IList).IsAssignableFrom(type) && info.GetCustomAttribute<TemplateGridAttribute>() != null)
                return BuildGrid(info);
            if (typeof(TemplateAsset).IsAssignableFrom(type))
                return BuildReference(info);
            if (type == typeof(ActorTargetRef))
                return BuildTarget(info);
            return null;
        }

        static VisualElement BuildPlaceholderRow(string name)
        {
            var field = new TextField { value = "–", tooltip = "Not editable yet" };
            field.SetEnabled(false);
            return BuildLabeledRow(name, field);
        }

        /// <summary>Section with a texture card, as in the Manipulators, for every referenced Texture
        /// Template, arranged in the lines of the group's PreviewRows.</summary>
        VisualElement BuildReferencePreviews()
        {
            var section = new VisualElement();
            section.style.width = Length.Percent(100);
            section.style.marginTop = 8;

            var cards = new Dictionary<string, NameTextureSlot>();
            foreach (var preview in m_referencePreviews)
                cards[preview.Name] = preview.Card;

            var placed = new HashSet<string>();
            if (m_previewRows != null)
            {
                foreach (var names in m_previewRows)
                    AddPreviewRow(section, names, cards, placed);
            }

            var rest = new List<string>();
            foreach (var preview in m_referencePreviews)
            {
                if (!placed.Contains(preview.Name))
                    rest.Add(preview.Name);
            }
            AddPreviewRow(section, rest, cards, placed);

            return section;
        }

        static void AddPreviewRow(VisualElement section, IReadOnlyList<string> names, Dictionary<string, NameTextureSlot> cards, HashSet<string> placed)
        {
            var row = new VisualElement();
            row.AddToClassList("manip-slots-row");
            foreach (var name in names)
            {
                if (!cards.TryGetValue(name, out var card) || !placed.Add(name))
                    continue;

                card.style.marginRight = 8;
                row.Add(card);
            }

            if (row.childCount > 0)
                section.Add(row);
        }

        static Label BuildNote(string text)
        {
            var note = new Label(text);
            note.AddToClassList(AcknexManipulatorStyles.TemplateBarNote);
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
            button.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
            row.Add(button);
            return row;
        }

        void ClearAllBools()
        {
            if (m_session == null || !m_session.IsEditing)
                return;

            bool changed = false;
            foreach (var property in m_boolProperties)
            {
                if (!(bool)property.GetValue(m_session.Current))
                    continue;

                m_session.NotifyEditing();
                property.SetValue(m_session.Current, false);
                changed = true;
            }

            if (!changed)
                return;

            m_session.NotifyEdited();
            Refresh();
        }

        VisualElement BuildGrid(PropertyInfo info)
        {
            var grid = new GridField(info, info.GetCustomAttribute<TemplateGridAttribute>(), LabelOf(info), () => m_session, () => m_refreshing);
            m_grids.Add(grid);
            m_refreshers.Add(grid.Refresh);
            return grid;
        }

        /// <summary>Palette source row: a PaletteSourceField.</summary>
        VisualElement BuildPaletteSource(PropertyInfo info)
        {
            var field = new PaletteSourceField();
            field.ValueChanged += value =>
            {
                if (m_refreshing || m_session == null || !m_session.IsEditing)
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, value);
                m_session.NotifyEdited();
            };

            m_refreshers.Add(() => field.SetValue(ReadValue<string>(info)));
            return BuildLabeledRow(LabelOf(info), field);
        }

        /// <summary>Palette range list: a PaletteRangeField.</summary>
        VisualElement BuildRanges(PropertyInfo info)
        {
            var field = new PaletteRangeField(info, LabelOf(info), () => m_session, () => m_refreshing);
            m_rangeField = field;
            m_refreshers.Add(field.Rebuild);
            return field;
        }

        /// <summary>Palette animation list: a PaletteAnimationField.</summary>
        VisualElement BuildAnimations(PropertyInfo info)
        {
            var field = new PaletteAnimationField(info, LabelOf(info), () => m_session, () => m_refreshing);
            m_animationField = field;
            m_refreshers.Add(field.Rebuild);
            return field;
        }

        /// <summary>Reference row: a TemplateReferenceField over the registry of the property's Template type.</summary>
        VisualElement BuildReference(PropertyInfo info)
        {
            var field = (ITemplateReferenceField)Activator.CreateInstance(typeof(TemplateReferenceField<>).MakeGenericType(info.PropertyType));
            NameTextureSlot card = null;
            if (info.PropertyType == typeof(TextureTemplate))
            {
                card = new NameTextureSlot();
                card.SetOffsetSectionVisible(false);
                card.SetCaption(LabelOf(info));
                TextureReferenceDetailView.ShowInSlot(card, null);
                m_referencePreviews.Add((info.Name, LabelOf(info), card));
            }

            field.ValueChanged += value =>
            {
                if (m_refreshing || m_session == null || !m_session.IsEditing)
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, value);
                m_session.NotifyEdited();
                if (card != null)
                    TextureReferenceDetailView.ShowInSlot(card, value as TextureTemplate);
            };

            m_references.Add(field);
            m_refreshers.Add(() =>
            {
                var value = (TemplateAsset)info.GetValue(m_session.Current);
                field.SetValue(value);
                if (card != null)
                    TextureReferenceDetailView.ShowInSlot(card, value as TextureTemplate);
            });
            return BuildLabeledRow(LabelOf(info), (VisualElement)field);
        }

        /// <summary>Target row: an ActorTargetField, which replaces the whole Target on each change.</summary>
        VisualElement BuildTarget(PropertyInfo info)
        {
            var field = new ActorTargetField();
            field.ValueChanged += value =>
            {
                if (m_refreshing || m_session == null || !m_session.IsEditing)
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, value);
                m_session.NotifyEdited();
            };

            m_refreshers.Add(() => field.SetValue((ActorTargetRef)info.GetValue(m_session.Current)));
            return BuildLabeledRow(LabelOf(info), field);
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

        static VisualElement BuildLabeledRow(string labelText, VisualElement field)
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

        /// <summary>Number row: a NumberStepperField. A float property's step is set through SetStep; an
        /// int property always steps by 1 (see IntegerSteppers).</summary>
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
                if (m_refreshing || m_session == null || !m_session.IsEditing)
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, isInteger ? Mathf.RoundToInt(value) : (object)value);
                m_session.NotifyEdited();

                // The Template may have corrected the value (e.g. a minimum); show what it holds.
                float actual = Convert.ToSingle(info.GetValue(m_session.Current));
                if (!Mathf.Approximately(actual, value))
                {
                    m_refreshing = true;
                    stepper.Value = actual;
                    m_refreshing = false;
                }
            };

            m_refreshers.Add(() => stepper.Value = Convert.ToSingle(info.GetValue(m_session.Current)));
            return BuildLabeledRow(LabelOf(info), stepper);
        }

        /// <summary>Text row: input is run through NameSanitizer on every change, except for a property marked
        /// with TemplateFileAttribute, which keeps the text as typed.</summary>
        VisualElement BuildTextRow(PropertyInfo info)
        {
            bool isFile = info.GetCustomAttribute<TemplateFileAttribute>() != null;
            var field = new TextField();
            field.RegisterValueChangedCallback(evt =>
            {
                string sanitized = isFile ? evt.newValue : NameSanitizer.Sanitize(evt.newValue);
                if (sanitized != evt.newValue)
                    field.SetValueWithoutNotify(sanitized);

                if (m_session == null || !m_session.IsEditing)
                    return;

                if (sanitized == ReadValue<string>(info))
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, sanitized);
                m_session.NotifyEdited();
            });

            m_refreshers.Add(() => field.SetValueWithoutNotify(ReadValue<string>(info)));
            return BuildLabeledRow(LabelOf(info), field);
        }

        void Wire<TValue>(PropertyInfo info, BaseField<TValue> field)
        {
            field.RegisterValueChangedCallback(evt =>
            {
                if (m_session == null || !m_session.IsEditing)
                    return;

                m_session.NotifyEditing();
                info.SetValue(m_session.Current, evt.newValue);
                m_session.NotifyEdited();
            });

            m_refreshers.Add(() => field.SetValueWithoutNotify(ReadValue<TValue>(info)));
        }

        TValue ReadValue<TValue>(PropertyInfo info)
        {
            object value = info.GetValue(m_session.Current);
            if (value == null)
                return typeof(TValue) == typeof(string) ? (TValue)(object)string.Empty : default;

            return (TValue)value;
        }
    }
}
