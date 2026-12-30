using UnityEngine.UIElements;
using uWED.Runtime.UI.Textures;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// Texture slot of a Manipulator: an Offset stepper above a TextureCard. Purely display-only;
    /// Name/variant selection lives in its own field elsewhere (GenericComboBoxField).
    ///
    /// A container hosts one or more side by side ("manip-slots-row" + "manip-slot"); a single
    /// visible slot fills the row via flex-grow.
    ///
    /// Holds no texture data of its own. The caller (e.g. a uWED.Acknex Manipulator reading its
    /// Template's Texture reference) fills the card after LoadValues().
    /// </summary>
    public class NameTextureSlot : VisualElement
    {
        /// <summary>The Texture Offset X/Y stepper.</summary>
        public Vector2StepperField OffsetStepper { get; }

        /// <summary>Caption, preview and texture info below the offset.</summary>
        public TextureCard Card { get; }
        /// <summary>Square preview image area of the card.</summary>
        public VisualElement TexturePreview => Card.Preview;
        /// <summary>Caption above the preview. Hidden while empty; set it with SetCaption.</summary>
        public Label TextureHintValue => Card.CaptionLabel;
        /// <summary>Read-only label showing the texture's Name.</summary>
        public Label TextureNameValue => Card.NameLabel;
        /// <summary>Label showing Scale X/Y; not written to by SetTexture().</summary>
        public Label ScaleValue => Card.InfoLabel;

        readonly Label m_offsetTitle;

        public NameTextureSlot()
        {
            UwedControlStyles.ApplyTo(this);
            AddToClassList("manip-slot");

            m_offsetTitle = new Label("Texture Offset");
            m_offsetTitle.AddToClassList("manip-section-title");
            Add(m_offsetTitle);

            OffsetStepper = new Vector2StepperField();
            Add(OffsetStepper);

            Card = new TextureCard { Info = "Scale X/Y: -" };
            Add(Card);
        }

        /// <summary>Sets the caption above the preview; an empty text hides it.</summary>
        public void SetCaption(string text) => Card.Caption = text;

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
            Card.SetImage(texture?.Value);
            Card.TextureName = texture?.Name;
        }
    }
}
