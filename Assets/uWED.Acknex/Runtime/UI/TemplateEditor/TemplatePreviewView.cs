using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Small preview image of a Template (see IPreviewSource). With several frames it plays them in a
    /// loop while attached to a panel; with none it shows a placeholder text.
    /// </summary>
    internal class TemplatePreviewView : VisualElement
    {
        const float Size = 96f;

        readonly Image m_image = new();
        readonly Label m_empty = new("No preview");
        IPreviewSource m_source;
        IVisualElementScheduledItem m_timer;
        int m_frame;

        /// <summary>Creates an empty preview.</summary>
        public TemplatePreviewView()
        {
            style.width = Size;
            style.height = Size;
            style.marginBottom = 6;
            style.alignSelf = Align.FlexStart;
            style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);

            m_image.scaleMode = ScaleMode.ScaleToFit;
            m_image.style.flexGrow = 1;
            Add(m_image);

            m_empty.style.position = Position.Absolute;
            m_empty.style.left = 0;
            m_empty.style.right = 0;
            m_empty.style.top = 0;
            m_empty.style.bottom = 0;
            m_empty.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_empty.AddToClassList(AcknexManipulatorStyles.TemplateBarNote);
            Add(m_empty);

            RegisterCallback<AttachToPanelEvent>(_ => StartPlayback());
            RegisterCallback<DetachFromPanelEvent>(_ => m_timer?.Pause());
        }

        /// <summary>Shows source's frames (null clears the preview).</summary>
        public void Show(IPreviewSource source)
        {
            m_source = source;
            m_frame = 0;
            StartPlayback();
        }

        void StartPlayback()
        {
            m_timer?.Pause();
            m_timer = null;

            var frames = m_source?.PreviewFrames;
            bool hasFrames = frames != null && frames.Count > 0;
            m_empty.style.display = hasFrames ? DisplayStyle.None : DisplayStyle.Flex;
            m_image.image = hasFrames ? frames[0] : null;
            if (!hasFrames || frames.Count < 2 || panel == null)
                return;

            long interval = (long)Mathf.Max(20f, m_source.PreviewFrameSeconds * 1000f);
            m_timer = schedule.Execute(Advance).Every(interval);
        }

        void Advance()
        {
            var frames = m_source?.PreviewFrames;
            if (frames == null || frames.Count == 0)
                return;

            m_frame = (m_frame + 1) % frames.Count;
            m_image.image = frames[m_frame];
        }
    }
}
