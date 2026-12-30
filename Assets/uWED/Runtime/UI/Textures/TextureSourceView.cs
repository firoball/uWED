using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// Square image box showing the DisplayTexture of an ITextureSource (Show) or a Unity texture
    /// (SetImage), or "No preview" while it has no image (the text is left out of boxes smaller than
    /// MinSizeForText). It follows the source's animation without any timing of its own (see
    /// TextureDisplayBinding). Uses the "manip-texture-preview" classes.
    /// </summary>
    [UxmlElement]
    public partial class TextureSourceView : VisualElement
    {
        const float MinSizeForText = 64f;
        const float DefaultSize = 96f;

        readonly TextureDisplayBinding m_binding;
        readonly Label m_empty = new Label("No preview");
        float m_size;

        /// <summary>Edge length of the box in pixels.</summary>
        [UxmlAttribute]
        public float Size
        {
            get => m_size;
            set
            {
                m_size = value;
                style.width = value;
                style.height = value;

                if (value >= MinSizeForText)
                    Add(m_empty);
                else
                    m_empty.RemoveFromHierarchy();
            }
        }

        /// <summary>Creates an empty view of the default size.</summary>
        public TextureSourceView() : this(DefaultSize) { }

        /// <summary>Creates an empty view of size x size pixels.</summary>
        public TextureSourceView(float size)
        {
            UwedControlStyles.ApplyTo(this);
            style.flexShrink = 0;
            AddToClassList("manip-texture-preview");
            m_empty.AddToClassList("manip-texture-preview-label");
            Size = size;

            m_binding = new TextureDisplayBinding(this, m_empty);
            m_binding.Show(null);
        }

        /// <summary>Shows source (null shows the empty state).</summary>
        public void Show(ITextureSource source) => m_binding.Show(source);

        /// <summary>Shows a Texture2D or RenderTexture; anything else shows the empty state.</summary>
        public void SetImage(UnityEngine.Texture image)
        {
            m_binding.Show(null);

            Background? background = image switch
            {
                Texture2D texture2D => Background.FromTexture2D(texture2D),
                RenderTexture renderTexture => Background.FromRenderTexture(renderTexture),
                _ => null,
            };

            if (!background.HasValue)
                return;

            style.backgroundImage = new StyleBackground(background.Value);
            m_empty.style.display = DisplayStyle.None;
        }
    }
}
