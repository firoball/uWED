using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// Keeps Tab navigation inside a window. The default navigation runs untouched; if it lands outside
    /// the window (only possible at its first or last control), focus wraps to the last control (Shift+Tab)
    /// or the first one (Tab).
    /// </summary>
    public class FocusTrap
    {
        readonly VisualElement m_root;
        bool m_tabbingBackwards;

        /// <summary>Traps focus inside root while it is displayed. host is any element attached to the same
        /// panel as root; the trap follows its attachment.</summary>
        public FocusTrap(VisualElement host, VisualElement root)
        {
            m_root = root;

            m_root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Tab)
                    m_tabbingBackwards = evt.shiftKey;
            }, TrickleDown.TrickleDown);

            // Registered on the panel root, not on root, since the escaping element is by definition
            // not a descendant of root anymore.
            host.RegisterCallback<AttachToPanelEvent>(evt =>
                evt.destinationPanel?.visualTree.RegisterCallback<FocusInEvent>(OnPanelFocusIn, TrickleDown.TrickleDown));
            host.RegisterCallback<DetachFromPanelEvent>(evt =>
                evt.originPanel?.visualTree.UnregisterCallback<FocusInEvent>(OnPanelFocusIn, TrickleDown.TrickleDown));
        }

        /// <summary>Takes every ScrollView below container and its scrollbars (sliders and buttons) out of
        /// the Tab order. The controls placed inside the ScrollViews stay Tab stops.</summary>
        public static void ExcludeScrollbars(VisualElement container)
        {
            container.Query<ScrollView>().ForEach(scroll =>
            {
                scroll.focusable = false;
                scroll.Query<Scroller>().ForEach(scroller =>
                {
                    scroller.focusable = false;
                    scroller.Query<VisualElement>().ForEach(element => element.focusable = false);
                });
            });
        }

        void OnPanelFocusIn(FocusInEvent evt)
        {
            if (m_root.style.display != DisplayStyle.Flex) return;
            if (evt.target is VisualElement target && target != m_root && !m_root.Contains(target))
                FocusEdgeControl(m_tabbingBackwards);
        }

        /// <summary>Focuses the first (or, if last is set, the last) control of the window that can take
        /// focus through the Tab key. Falls back to the window root if there is none.</summary>
        void FocusEdgeControl(bool last)
        {
            VisualElement edge = null;
            m_root.Query<VisualElement>().ForEach(element =>
            {
                if (element != m_root && element.tabIndex >= 0 && element.canGrabFocus && (last || edge == null))
                    edge = element;
            });

            (edge ?? m_root).Focus();
        }
    }
}
