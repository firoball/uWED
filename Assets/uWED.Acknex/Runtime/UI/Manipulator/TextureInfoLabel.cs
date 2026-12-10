using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// One-line description of a TextureTemplate: "[prefix: ]name  ·  WxH  ·  Scale x/y[  ·  suffix]", with
    /// "-" for the parts it doesn't have. The size is that of the current image, so the text follows the
    /// Template while the label is attached to a panel.
    /// </summary>
    public class TextureInfoLabel : Label
    {
        readonly string m_prefix;
        readonly string m_suffix;
        TextureTemplate m_texture;
        bool m_subscribed;

        /// <summary>Creates the label for texture (may be null). prefix and suffix are optional extra
        /// segments before and after the Texture's own.</summary>
        public TextureInfoLabel(TextureTemplate texture, string prefix = null, string suffix = null)
        {
            m_texture = texture;
            m_prefix = prefix;
            m_suffix = suffix;
            RegisterCallback<AttachToPanelEvent>(_ => Subscribe());
            RegisterCallback<DetachFromPanelEvent>(_ => Unsubscribe());
            Update();
        }

        void Subscribe()
        {
            if (m_subscribed || m_texture == null)
                return;

            m_texture.DisplayTextureChanged += Update;
            m_subscribed = true;
            Update();
        }

        void Unsubscribe()
        {
            if (!m_subscribed)
                return;

            m_texture.DisplayTextureChanged -= Update;
            m_subscribed = false;
        }

        void Update()
        {
            string prefixPart = string.IsNullOrEmpty(m_prefix) ? string.Empty : $"{m_prefix}: ";
            string suffixPart = string.IsNullOrEmpty(m_suffix) ? string.Empty : $"  ·  {m_suffix}";

            if (m_texture == null)
            {
                text = $"{prefixPart}-{suffixPart}";
                return;
            }

            var image = m_texture.DisplayTexture;
            string size = image != null ? $"{image.width}x{image.height}" : "-";
            text = $"{prefixPart}{m_texture.Name ?? "-"}  ·  {size}  ·  Scale {m_texture.Scale_x:0.###}/{m_texture.Scale_y:0.###}{suffixPart}";
        }
    }
}
