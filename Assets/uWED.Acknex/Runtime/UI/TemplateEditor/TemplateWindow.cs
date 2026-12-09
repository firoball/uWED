using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Overlay window for browsing, editing, creating, renaming and deleting the Acknex Templates of one
    /// type, opened from the uWED toolbar's Templates menu. The Templates no instance in the open map uses
    /// are greyed out in the browser. The map can't change while the window is open, so the usage counts
    /// are read once on Open. Edits are applied or discarded with the footer buttons; leaving a Template,
    /// creating one or closing the window with pending edits asks first.
    /// </summary>
    internal class TemplateWindow : VisualElement, ITemplateWindow
    {
        readonly IManipulatorSettings m_settings;
        readonly IReadOnlyList<ITemplateTypePane> m_panes;
        readonly VisualElement m_root;
        readonly Label m_typeLabel;
        readonly VisualElement m_listHost;
        readonly VisualElement m_detailHost;
        readonly Label m_status;
        readonly FloatField m_linearStepField;
        readonly VisualElement m_stepBar;
        readonly VisualElement m_panel;
        readonly VisualElement m_split;
        readonly VisualElement m_footer;
        readonly Button m_closeButton;
        readonly Button m_applyButton;
        readonly Button m_discardButton;
        readonly VisualElement m_prompt;
        readonly Label m_promptMessage;
        readonly VisualElement m_promptButtons;

        VisualElement m_focusBeforePrompt;

        ITemplateTypePane m_activePane;

        /// <inheritdoc/>
        public VisualElement Element => this;

        /// <summary>Builds the window from the shared Manipulator scaffold baseUxml. panes are indexed by
        /// the type index passed to Open.</summary>
        public TemplateWindow(VisualTreeAsset baseUxml, IManipulatorSettings settings, IReadOnlyList<ITemplateTypePane> panes)
        {
            m_settings = settings;
            m_panes = panes;
            AcknexManipulatorStyles.ApplyTo(this);
            this.StretchToParentSize();
            pickingMode = PickingMode.Ignore;

            VisualElement instance = baseUxml.Instantiate();
            instance.StretchToParentSize();
            instance.pickingMode = PickingMode.Ignore;

            m_root = instance.Q<VisualElement>("ManipulatorRoot");
            m_root.style.display = DisplayStyle.None;
            m_root.pickingMode = PickingMode.Position;
            m_root.focusable = true;
            m_root.tabIndex = -1;

            m_panel = instance.Q<VisualElement>("ManipulatorPanel");
            m_panel.AddToClassList(AcknexManipulatorStyles.TemplateWindowPanel);
            m_typeLabel = instance.Q<Label>("manip-type-label");

            m_closeButton = instance.Q<Button>("manip-close-button");
            m_closeButton.focusable = false;
            m_closeButton.clicked += RequestClose;

            m_linearStepField = instance.Q<FloatField>("manip-linear-step");
            m_linearStepField.SetValueWithoutNotify(settings.LinearStep);
            m_linearStepField.RegisterValueChangedCallback(evt =>
            {
                m_settings.LinearStep = evt.newValue;
                foreach (var pane in m_panes)
                    pane.SetStep(evt.newValue);
            });

            // Templates have no angle fields.
            var angleStepField = instance.Q<FloatField>("manip-angle-step");
            var angleStepLabel = angleStepField.parent[angleStepField.parent.IndexOf(angleStepField) - 1];
            angleStepLabel.RemoveFromHierarchy();
            angleStepField.RemoveFromHierarchy();
            m_stepBar = instance.Q<VisualElement>("manip-settings-bar");

            m_footer = instance.Q<VisualElement>("manip-footer");
            m_applyButton = instance.Q<Button>("manip-ok-button");
            m_applyButton.text = "Apply";
            m_applyButton.tooltip = "Apply the changes to the Template";
            m_applyButton.clicked += () => m_activePane?.Apply();

            m_discardButton = instance.Q<Button>("manip-cancel-button");
            m_discardButton.text = "Discard";
            m_discardButton.tooltip = "Drop the changes made since the last Apply";
            m_discardButton.clicked += () => m_activePane?.Discard();

            var closeFooterButton = new Button(RequestClose) { text = "Close" };
            foreach (string className in m_discardButton.GetClasses())
                closeFooterButton.AddToClassList(className);
            m_footer.Add(closeFooterButton);

            m_status = new Label();
            m_status.AddToClassList(AcknexManipulatorStyles.TemplateWindowStatus);
            m_footer.parent.Insert(m_footer.parent.IndexOf(m_footer), m_status);

            m_prompt = new VisualElement();
            m_prompt.AddToClassList(AcknexManipulatorStyles.TemplateConfirm);
            m_prompt.style.display = DisplayStyle.None;
            var promptBox = new VisualElement();
            promptBox.AddToClassList(AcknexManipulatorStyles.TemplateConfirmBox);
            m_promptMessage = new Label();
            promptBox.Add(m_promptMessage);
            m_promptButtons = new VisualElement();
            m_promptButtons.AddToClassList(AcknexManipulatorStyles.TemplateConfirmButtons);
            promptBox.Add(m_promptButtons);
            m_prompt.Add(promptBox);
            m_panel.Add(m_prompt);

            foreach (var pane in panes)
            {
                pane.StatusChanged += message => m_status.text = message;
                pane.PromptRequested += ShowPrompt;
                pane.DirtyChanged += () =>
                {
                    if (pane == m_activePane)
                        UpdateFooter();
                };
            }

            m_listHost = new VisualElement { style = { flexGrow = 1, minHeight = 0 } };
            m_detailHost = new VisualElement { style = { flexGrow = 1, minHeight = 0 } };

            var left = new VisualElement();
            left.AddToClassList(AcknexManipulatorStyles.TemplateWindowPane);
            left.Add(m_listHost);

            var right = new VisualElement();
            right.AddToClassList(AcknexManipulatorStyles.TemplateWindowPane);
            right.Add(m_detailHost);

            var split = new TwoPaneSplitView(0, 300, TwoPaneSplitViewOrientation.Horizontal);
            split.AddToClassList(AcknexManipulatorStyles.TemplateWindowSplit);
            split.Add(left);
            split.Add(right);
            m_split = split;

            var tabView = instance.Q<TabView>("manip-tabview");
            tabView.parent.Insert(tabView.parent.IndexOf(tabView), split);
            tabView.RemoveFromHierarchy();

            m_root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape)
                    return;

                if (m_prompt.style.display == DisplayStyle.Flex)
                    HidePrompt();
                else
                    RequestClose();
                evt.StopPropagation();
            });

            new FocusTrap(this, m_root);

            Add(instance);
        }

        /// <inheritdoc/>
        public void Open(IMapUsageProvider usage, int typeIndex)
        {
            m_activePane?.Close();
            HidePrompt();
            m_activePane = m_panes[typeIndex];

            m_typeLabel.text = "Template Manager";
            m_status.text = string.Empty;
            m_linearStepField.SetValueWithoutNotify(m_settings.LinearStep);
            m_listHost.Clear();
            m_listHost.Add(m_activePane.ListSide);
            m_detailHost.Clear();
            m_detailHost.Add(m_activePane.DetailSide);

            m_root.style.display = DisplayStyle.Flex;
            m_activePane.HostStepBar(m_stepBar);
            m_activePane.Open(usage.GetNameCounts(m_activePane.DataType), m_settings.LinearStep);

            FocusTrap.ExcludeScrollbars(m_root);
            ExcludeSplitHandle();
            UpdateFooter();
            m_root.Focus();
        }

        void RequestClose()
        {
            if (m_activePane == null)
                CloseNow();
            else
                m_activePane.RequestLeave(CloseNow);
        }

        void CloseNow()
        {
            HidePrompt();
            m_activePane?.Close();
            m_activePane = null;
            m_root.style.display = DisplayStyle.None;
        }

        void UpdateFooter()
        {
            bool dirty = m_activePane != null && m_activePane.IsDirty;
            m_applyButton.SetEnabled(dirty);
            m_discardButton.SetEnabled(dirty);
        }

        // The drag line of the split view is operated with the mouse only.
        void ExcludeSplitHandle()
        {
            m_split.Query<VisualElement>().Where(element => element.name != null && element.name.StartsWith("unity-dragline"))
                .ForEach(element => element.focusable = false);
            m_split.Query<VisualElement>().Where(element => element.ClassListContains("unity-two-pane-split-view__dragline-anchor")
                    || element.ClassListContains("unity-two-pane-split-view__dragline"))
                .ForEach(element => element.focusable = false);
        }

        void ShowPrompt(string message, IReadOnlyList<PromptOption> options)
        {
            m_focusBeforePrompt = m_root.panel?.focusController.focusedElement as VisualElement;

            m_promptMessage.text = message;
            m_promptButtons.Clear();
            foreach (var option in options)
            {
                var chosen = option;
                var button = new Button(() =>
                {
                    HidePrompt();
                    chosen.OnChosen?.Invoke();
                }) { text = option.Label };
                m_promptButtons.Add(button);
            }

            m_prompt.style.display = DisplayStyle.Flex;
            m_split.SetEnabled(false);
            m_footer.SetEnabled(false);
            m_closeButton.SetEnabled(false);
            m_promptButtons[0].Focus();
        }

        void HidePrompt()
        {
            if (m_prompt.style.display != DisplayStyle.Flex)
                return;

            m_prompt.style.display = DisplayStyle.None;
            m_split.SetEnabled(true);
            m_footer.SetEnabled(true);
            m_closeButton.SetEnabled(true);
            UpdateFooter();

            if (m_focusBeforePrompt != null && m_focusBeforePrompt.canGrabFocus)
                m_focusBeforePrompt.Focus();
            else
                m_root.Focus();
            m_focusBeforePrompt = null;
        }
    }
}
