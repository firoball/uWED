using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Shows the DisplayTexture of an IPreviewSource as the background image of an existing element. The
    /// binding follows DisplayTextureChanged while the element is attached to a panel and drops the
    /// subscription when it is detached. emptyMarker, if given, is shown only while there is no image.
    /// </summary>
    public sealed class TextureDisplayBinding
    {
        readonly VisualElement m_target;
        readonly VisualElement m_emptyMarker;
        IPreviewSource m_source;
        bool m_subscribed;

        /// <summary>Creates a binding that draws into target.</summary>
        public TextureDisplayBinding(VisualElement target, VisualElement emptyMarker = null)
        {
            m_target = target;
            m_emptyMarker = emptyMarker;
            m_target.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            m_target.RegisterCallback<AttachToPanelEvent>(_ => Subscribe());
            m_target.RegisterCallback<DetachFromPanelEvent>(_ => Unsubscribe());
        }

        /// <summary>Shows source (null shows nothing).</summary>
        public void Show(IPreviewSource source)
        {
            Unsubscribe();
            m_source = source;
            if (m_target.panel != null)
                Subscribe();

            Apply();
        }

        void Subscribe()
        {
            if (m_subscribed || m_source == null)
                return;

            m_source.DisplayTextureChanged += Apply;
            m_subscribed = true;
            Apply();
        }

        void Unsubscribe()
        {
            if (!m_subscribed)
                return;

            m_source.DisplayTextureChanged -= Apply;
            m_subscribed = false;
        }

        void Apply()
        {
            Texture2D texture = m_source?.DisplayTexture;
            m_target.style.backgroundImage = texture != null
                ? new StyleBackground(Background.FromTexture2D(texture))
                : new StyleBackground(StyleKeyword.None);

            if (m_emptyMarker != null)
                m_emptyMarker.style.display = texture != null ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
