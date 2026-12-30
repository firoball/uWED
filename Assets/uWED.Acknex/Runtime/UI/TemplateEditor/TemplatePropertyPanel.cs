using System;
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
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Textures;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// PropertyPanel of a Template type. Adds the fields for palette
    /// sources, palette ranges and animations, Actor Targets and Template references, the Texture cards of
    /// referenced Textures, and the preview, bitmap and palette views of a TemplatePropertyGroup. A host
    /// outside a Manipulator must load ManipulatorBase.uss and AcknexManipulatorStyles itself.
    /// </summary>
    public class TemplatePropertyPanel : PropertyPanel
    {
        const float PreviewSize = 96f;

        // Filled while the base constructor builds the fields.
        readonly Dictionary<string, NameTextureSlot> m_cards = new();
        readonly List<(string Name, string Caption, NameTextureSlot Card)> m_referencePreviews = new();
        PaletteRangeField m_rangeField;
        PaletteAnimationField m_animationField;

        readonly IReadOnlyList<IReadOnlyList<string>> m_previewRows;
        TextureSourceView m_preview;
        SliderInt m_sideSelector;
        TextureSideSource m_sideSource;
        TextureTemplate m_sideTexture;
        BitmapRegionField m_bitmapField;
        PaletteStrip m_paletteStrip;

        TemplateEditSession TemplateSession => (TemplateEditSession)Session;

        /// <summary>Builds the panel of group for templateType, plus the Texture cards, preview, bitmap or
        /// palette views the group asks for.</summary>
        public TemplatePropertyPanel(Type templateType, TemplatePropertyGroup group)
            : base(templateType, group)
        {
            m_previewRows = group.PreviewRows;
            if (m_referencePreviews.Count > 0)
                Insert(0, BuildReferencePreviews());

            if (group.ShowPreview && typeof(ITextureSource).IsAssignableFrom(templateType))
            {
                m_preview = new TextureSourceView(PreviewSize) { style = { marginBottom = 6, alignSelf = Align.FlexStart } };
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
                    RegisterCallback<AttachToPanelEvent>(_ =>
                    {
                        if (Session != null)
                            ShowPreview();
                    });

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
                m_bitmapField = new BitmapRegionField(() => TemplateSession, Refresh);
                PlaceBitmapField();
            }

            if (group.ShowPalette && typeof(PaletteAsset).IsAssignableFrom(templateType))
            {
                m_paletteStrip = new PaletteStrip(() => TemplateSession, Refresh);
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
            foreach (var property in Properties)
            {
                if (Array.IndexOf(RegionFields, property.Name) >= 0)
                    return true;
            }
            return false;
        }

        // Children of the panel correspond one to one, in order, to Properties.
        bool IsRegionField(int childIndex)
        {
            return childIndex < Properties.Count && Array.IndexOf(RegionFields, Properties[childIndex].Name) >= 0;
        }

        protected override void OnRefreshed()
        {
            ShowPreview();
            m_bitmapField?.Refresh();
            m_paletteStrip?.Refresh();
        }

        // A Texture is shown by the panel's side source, so that unsaved edits are visible. A Sky Texture
        // shows all sides at once, so it has no selector.
        void ShowPreview()
        {
            if (m_preview == null)
                return;

            ITextureSource source = Session.CurrentAsset as ITextureSource;
            var texture = source as TextureTemplate;
            if (m_sideSelector != null)
            {
                bool selectable = texture != null && texture.Sides > 1 && !texture.Sky;
                m_sideSelector.style.display = selectable ? DisplayStyle.Flex : DisplayStyle.None;
                int side = 0;
                if (selectable)
                {
                    int current = Session.OriginalAsset == m_sideTexture ? m_sideSelector.value : 1;
                    m_sideSelector.highValue = texture.Sides;
                    m_sideSelector.SetValueWithoutNotify(Mathf.Clamp(current, 1, texture.Sides));
                    side = m_sideSelector.value - 1;
                }

                // The original, because every edit session works on a new copy of it.
                m_sideTexture = Session.OriginalAsset as TextureTemplate;
                if (texture != null)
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

        protected override void OnEdited()
        {
            if (m_sideSource != null)
            {
                ShowPreview();
                m_sideSource.Rebuild();
            }

            m_bitmapField?.Refresh();
            m_paletteStrip?.Refresh();
        }

        protected override VisualElement BuildField(PropertyInfo info)
        {
            Type type = info.PropertyType;
            if (type == typeof(string) && info.GetCustomAttribute<TemplatePaletteSourceAttribute>() != null)
                return BuildPaletteSource(info);
            if (type == typeof(List<PaletteRange>))
                return BuildRanges(info);
            if (type == typeof(List<PaletteAnimation>))
                return BuildAnimations(info);
            if (type == typeof(ActorTargetRef))
                return BuildTarget(info);
            return base.BuildField(info);
        }

        protected override GridField CreateGridField(PropertyInfo info, PropertyGridAttribute grid)
            => new TemplateGridField(info, grid, LabelOf(info), () => Session, () => IsRefreshing, CreateReferenceField);

        protected override IAssetReferenceField CreateReferenceField(Type assetType)
            => typeof(TemplateAsset).IsAssignableFrom(assetType)
                ? (IAssetReferenceField)Activator.CreateInstance(typeof(TemplateReferenceField<>).MakeGenericType(assetType))
                : null;

        protected override void OnReferenceAdded(PropertyInfo info)
        {
            if (info.PropertyType != typeof(TextureTemplate))
                return;

            var card = new NameTextureSlot();
            card.SetOffsetSectionVisible(false);
            card.SetCaption(LabelOf(info));
            TextureReferenceDetailView.ShowInSlot(card, null);
            m_cards[info.Name] = card;
            m_referencePreviews.Add((info.Name, LabelOf(info), card));
        }

        protected override void OnReferenceShown(PropertyInfo info, NamedAsset value)
        {
            if (m_cards.TryGetValue(info.Name, out var card))
                TextureReferenceDetailView.ShowInSlot(card, value as TextureTemplate);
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

        /// <summary>Palette source row: a PaletteSourceField.</summary>
        VisualElement BuildPaletteSource(PropertyInfo info)
        {
            var field = new PaletteSourceField();
            field.ValueChanged += value => Write(info, value);
            AddRefresher(() => field.SetValue(ReadValue<string>(info)));
            return BuildLabeledRow(LabelOf(info), field);
        }

        /// <summary>Palette range list: a PaletteRangeField.</summary>
        VisualElement BuildRanges(PropertyInfo info)
        {
            var field = new PaletteRangeField(info, LabelOf(info), () => TemplateSession, () => IsRefreshing);
            m_rangeField = field;
            AddRefresher(field.Rebuild);
            return field;
        }

        /// <summary>Palette animation list: a PaletteAnimationField.</summary>
        VisualElement BuildAnimations(PropertyInfo info)
        {
            var field = new PaletteAnimationField(info, LabelOf(info), () => TemplateSession, () => IsRefreshing);
            m_animationField = field;
            AddRefresher(field.Rebuild);
            return field;
        }

        /// <summary>Target row: an ActorTargetField, which replaces the whole Target on each change.</summary>
        VisualElement BuildTarget(PropertyInfo info)
        {
            var field = new ActorTargetField();
            field.ValueChanged += value => Write(info, value);
            AddRefresher(() => field.SetValue(ReadValue<ActorTargetRef>(info)));
            return BuildLabeledRow(LabelOf(info), field);
        }
    }
}
