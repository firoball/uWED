using UnityEngine.UIElements;
using uWED.Runtime.Editing;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// A tab with a SharedEditBar above its content, which is disabled until the bound session is editing.
    /// Tabs bound to the same session act together: Edit, Apply or Discard on one acts on all.
    /// </summary>
    public class EditTab : Tab
    {
        readonly SharedEditBar m_bar = new SharedEditBar();
        IEditSession m_session;

        /// <summary>The element below the bar.</summary>
        protected VisualElement Content { get; }

        /// <summary>The bar above the content.</summary>
        public SharedEditBar Bar => m_bar;

        /// <summary>Creates a tab titled title showing content.</summary>
        public EditTab(string title, VisualElement content)
        {
            label = title;
            Content = content;

            var scroll = new ScrollView();
            RemoveFromFocusOrder(scroll);
            scroll.Add(m_bar);
            scroll.Add(content);
            Add(scroll);

            content.SetEnabled(false);
        }

        /// <summary>Binds the bar and the content to session (null unbinds); title is shown in the bar.</summary>
        public void Bind(IEditSession session, string title)
        {
            if (m_session != null)
                m_session.StateChanged -= UpdateEnabled;

            m_session = session;
            if (m_session != null)
                m_session.StateChanged += UpdateEnabled;

            m_bar.Bind(session, title);
            BindContent(session);
            UpdateEnabled();
        }

        /// <summary>Makes the content read and write session.</summary>
        protected virtual void BindContent(IEditSession session) { }

        /// <summary>Sets the step of the content's number fields.</summary>
        public virtual void SetStep(float step) { }

        /// <summary>Reloads the content from the bound asset.</summary>
        public virtual void Refresh() { }

        /// <summary>Takes the scroll view and its scrollbars (sliders and buttons) out of the Tab order, so
        /// only the controls placed in it are Tab stops.</summary>
        static void RemoveFromFocusOrder(ScrollView scroll)
        {
            scroll.focusable = false;
            scroll.Query<Scroller>().ForEach(scroller =>
            {
                scroller.focusable = false;
                scroller.Query<VisualElement>().ForEach(element => element.focusable = false);
            });
        }

        void UpdateEnabled() => Content.SetEnabled(m_session != null && m_session.IsEditing);
    }
}
