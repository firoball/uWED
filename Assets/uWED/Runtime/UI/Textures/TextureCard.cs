using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// Card describing one texture: an optional caption, a TextureSourceView as preview, the texture's
    /// name and a free info line. The image comes from an ITextureSource (Show) or from a Unity texture
    /// (SetImage).
    /// </summary>
    [UxmlElement]
    public partial class TextureCard : VisualElement
    {
        const string NoName = "-";

        readonly TextureSourceView m_view = new TextureSourceView();

        /// <summary>Label of the caption, hidden while empty.</summary>
        public Label CaptionLabel { get; } = new Label();

        /// <summary>Square preview image area.</summary>
        public VisualElement Preview => m_view;

        /// <summary>Label of the texture's name.</summary>
        public Label NameLabel { get; } = new Label(NoName);

        /// <summary>Label of the info line.</summary>
        public Label InfoLabel { get; } = new Label();

        /// <summary>Caption above the preview; an empty text hides it.</summary>
        [UxmlAttribute]
        public string Caption
        {
            get => CaptionLabel.text;
            set
            {
                CaptionLabel.text = value ?? string.Empty;
                CaptionLabel.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Name shown below the preview, "-" if empty.</summary>
        [UxmlAttribute]
        public string TextureName
        {
            get => NameLabel.text;
            set => NameLabel.text = string.IsNullOrEmpty(value) ? NoName : value;
        }

        /// <summary>Text of the info line below the name.</summary>
        [UxmlAttribute]
        public string Info
        {
            get => InfoLabel.text;
            set => InfoLabel.text = value ?? string.Empty;
        }

        /// <summary>Creates an empty card.</summary>
        public TextureCard()
        {
            UwedControlStyles.ApplyTo(this);
            AddToClassList("manip-texture-card");

            CaptionLabel.AddToClassList("manip-section-title");
            CaptionLabel.style.display = DisplayStyle.None;
            Add(CaptionLabel);

            Add(m_view);

            var nameRow = new VisualElement();
            nameRow.AddToClassList("manip-texture-name-row");
            NameLabel.AddToClassList("manip-texture-info-label");
            nameRow.Add(NameLabel);
            Add(nameRow);

            InfoLabel.AddToClassList("manip-texture-info-label");
            Add(InfoLabel);
        }

        /// <summary>Shows the image of source and follows its changes; null shows the empty state.</summary>
        public void Show(ITextureSource source) => m_view.Show(source);

        /// <summary>Shows a Texture2D or RenderTexture; anything else shows the empty state.</summary>
        public void SetImage(UnityEngine.Texture image) => m_view.SetImage(image);
    }
}
