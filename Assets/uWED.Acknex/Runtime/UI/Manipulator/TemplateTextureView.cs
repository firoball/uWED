using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Square image box showing the DisplayTexture of an IPreviewSource, or "No preview" while it has
    /// none (the text is left out of boxes smaller than MinSizeForText). It follows the source's animation
    /// without any timing of its own (see TextureDisplayBinding). Uses uWED core's "manip-texture-preview"
    /// classes.
    /// </summary>
    public class TemplateTextureView : VisualElement
    {
        const float MinSizeForText = 64f;

        readonly TextureDisplayBinding m_binding;

        /// <summary>Creates an empty view of size x size pixels.</summary>
        public TemplateTextureView(float size)
        {
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            AddToClassList("manip-texture-preview");

            Label empty = null;
            if (size >= MinSizeForText)
            {
                empty = new Label("No preview");
                empty.AddToClassList("manip-texture-preview-label");
                Add(empty);
            }

            m_binding = new TextureDisplayBinding(this, empty);
            m_binding.Show(null);
        }

        /// <summary>Shows source (null shows the empty state).</summary>
        public void Show(IPreviewSource source) => m_binding.Show(source);
    }
}
