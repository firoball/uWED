using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// Texture-display slot: an Offset stepper, then a Texture card (optional
    /// caption above a square preview, read-only Name label below, Scale X/Y
    /// below that). Purely display-only - Name/variant
    /// selection lives in its own field elsewhere (GenericComboBoxField),
    /// not in this slot.
    ///
    /// A container hosts one or more side by side ("manip-slots-row" +
    /// "manip-slot"); a single visible slot fills the row via flex-grow.
    ///
    /// The caption is a free-standing Label (no backing property) for telling
    /// multiple visible textures apart - not user-editable.
    ///
    /// Holds no texture data of its own. The caller (e.g. a uWED.Acknex
    /// Manipulator reading its Template's Texture reference) calls
    /// SetTexture() after LoadValues(). Scale X/Y isn't written by SetTexture().
    /// </summary>
    public class NameTextureSlot : VisualElement
    {
        /// <summary>The Texture Offset X/Y stepper.</summary>
        public Vector2StepperField OffsetStepper { get; }

        /// <summary>Square preview image area - background image is set via SetTexture().</summary>
        public VisualElement TexturePreview { get; }
        /// <summary>Caption above the preview, naming the slot. Hidden while empty; set it with SetCaption.</summary>
        public Label TextureHintValue { get; }
        /// <summary>Read-only label showing the texture's Name.</summary>
        public Label TextureNameValue { get; }
        /// <summary>Label showing Scale X/Y; not written to by SetTexture().</summary>
        public Label ScaleValue { get; }

        readonly Label m_offsetTitle;
        readonly Label m_previewPlaceholderLabel;

        public NameTextureSlot()
        {
            AddToClassList("manip-slot");

            // --- Texture Offset ---
            m_offsetTitle = new Label("Texture Offset");
            m_offsetTitle.AddToClassList("manip-section-title");
            Add(m_offsetTitle);

            OffsetStepper = new Vector2StepperField();
            Add(OffsetStepper);

            // --- Texture ---
            TextureHintValue = new Label();
            TextureHintValue.AddToClassList("manip-section-title");
            TextureHintValue.style.display = DisplayStyle.None;
            Add(TextureHintValue);

            var textureCard = new VisualElement();
            textureCard.AddToClassList("manip-texture-card");

            TexturePreview = new VisualElement();
            TexturePreview.AddToClassList("manip-texture-preview");

            m_previewPlaceholderLabel = new Label("No preview");
            m_previewPlaceholderLabel.AddToClassList("manip-texture-preview-label");
            TexturePreview.Add(m_previewPlaceholderLabel);

            textureCard.Add(TexturePreview);

            var textureNameRow = new VisualElement();
            textureNameRow.AddToClassList("manip-texture-name-row");

            TextureNameValue = new Label("-");
            TextureNameValue.AddToClassList("manip-texture-info-label");
            textureNameRow.Add(TextureNameValue);

            textureCard.Add(textureNameRow);

            var scaleLabel = new Label("Scale X/Y: -");
            scaleLabel.AddToClassList("manip-texture-info-label");
            ScaleValue = scaleLabel;
            textureCard.Add(scaleLabel);

            Add(textureCard);
        }

        /// <summary>Sets the caption above the preview; an empty text hides it.</summary>
        public void SetCaption(string text)
        {
            TextureHintValue.text = text ?? string.Empty;
            TextureHintValue.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Hides the Texture Offset title/stepper, for object types
        /// with no per-slot offset property.</summary>
        public void SetOffsetSectionVisible(bool visible)
        {
            var display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            m_offsetTitle.style.display = display;
            OffsetStepper.style.display = display;
        }

        /// <summary>
        /// Displays the texture's preview image and Name, or resets to the
        /// placeholder state if <paramref name="texture"/> or its Value is
        /// null. Doesn't touch ScaleValue.
        /// </summary>
        public void SetTexture(Texture texture)
        {
            Background? background = texture?.Value switch
            {
                Texture2D tex2D => Background.FromTexture2D(tex2D),
                RenderTexture renderTex => Background.FromRenderTexture(renderTex),
                _ => null, // no Value, or a type UI Toolkit can't show as a flat preview (e.g. Cubemap/Texture3D)
            };

            bool hasPreview = background.HasValue;
            TexturePreview.style.backgroundImage = hasPreview ? new StyleBackground(background.Value) : null;
            m_previewPlaceholderLabel.style.display = hasPreview ? DisplayStyle.None : DisplayStyle.Flex;

            TextureNameValue.text = texture != null ? texture.Name : "-";
        }
    }
}
