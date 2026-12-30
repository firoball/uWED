using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Overlay window for browsing, editing, creating, renaming and deleting the assets of one type. Each
    /// type is an IAssetPane; the window shows the list and the editor of the opened one side by side.
    /// The map can't change while the window is open. Edits are applied or discarded with the footer
    /// buttons; leaving an asset, creating one or closing the window with pending edits asks first.
    /// </summary>
    public class AssetWindow : VisualElement, ITemplateWindow
    {
        const string PanelClass = "manip-asset-window";
        const string SplitClass = "manip-asset-window-split";
        const string PaneClass = "manip-asset-window-pane";
        const string StatusClass = "manip-asset-window-status";

        readonly IManipulatorSettings m_settings;
        readonly IReadOnlyList<IAssetPane> m_panes;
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
        readonly ConfirmOverlay m_prompt;

        readonly string m_title;

        IAssetPane m_activePane;

        /// <inheritdoc/>
        public VisualElement Element => this;

        /// <summary>Builds the window from the shared Manipulator scaffold baseUxml. panes are indexed by
        /// the type index passed to Open. title heads the window, itemNoun names an asset in tooltips.</summary>
        public AssetWindow(VisualTreeAsset baseUxml, IManipulatorSettings settings, IReadOnlyList<IAssetPane> panes,
            string title = "Asset Manager", string itemNoun = "asset")
        {
            m_title = title;
            m_settings = settings;
            m_panes = panes;
            UwedControlStyles.ApplyTo(this);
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
            m_panel.AddToClassList(PanelClass);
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

            // Assets have no angle fields.
            var angleStepField = instance.Q<FloatField>("manip-angle-step");
            var angleStepLabel = angleStepField.parent[angleStepField.parent.IndexOf(angleStepField) - 1];
            angleStepLabel.RemoveFromHierarchy();
            angleStepField.RemoveFromHierarchy();
            m_stepBar = instance.Q<VisualElement>("manip-settings-bar");

            m_footer = instance.Q<VisualElement>("manip-footer");
            m_applyButton = instance.Q<Button>("manip-ok-button");
            m_applyButton.text = "Apply";
            m_applyButton.tooltip = $"Apply the changes to the {itemNoun}";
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
            m_status.AddToClassList(StatusClass);
            m_footer.parent.Insert(m_footer.parent.IndexOf(m_footer), m_status);

            m_prompt = new ConfirmOverlay { FallbackFocus = m_root };
            m_prompt.Closed += UpdateFooter;
            m_panel.Add(m_prompt);

            foreach (var pane in panes)
            {
                pane.StatusChanged += message => m_status.text = message;
                pane.PromptRequested += m_prompt.Show;
                pane.DirtyChanged += () =>
                {
                    if (pane == m_activePane)
                        UpdateFooter();
                };
            }

            m_listHost = new VisualElement { style = { flexGrow = 1, minHeight = 0 } };
            m_detailHost = new VisualElement { style = { flexGrow = 1, minHeight = 0 } };

            var left = new VisualElement();
            left.AddToClassList(PaneClass);
            left.Add(m_listHost);

            var right = new VisualElement();
            right.AddToClassList(PaneClass);
            right.Add(m_detailHost);

            var split = new TwoPaneSplitView(0, 300, TwoPaneSplitViewOrientation.Horizontal);
            split.AddToClassList(SplitClass);
            split.Add(left);
            split.Add(right);
            m_split = split;
            m_prompt.Block(m_split, m_footer, m_closeButton);

            var tabView = instance.Q<TabView>("manip-tabview");
            tabView.parent.Insert(tabView.parent.IndexOf(tabView), split);
            tabView.RemoveFromHierarchy();

            m_root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape)
                    return;

                if (m_prompt.IsOpen)
                    m_prompt.Close();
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
            m_prompt.Close();
            m_activePane = m_panes[typeIndex];

            m_typeLabel.text = m_title;
            m_status.text = string.Empty;
            m_linearStepField.SetValueWithoutNotify(m_settings.LinearStep);
            m_listHost.Clear();
            m_listHost.Add(m_activePane.ListSide);
            m_detailHost.Clear();
            m_detailHost.Add(m_activePane.DetailSide);

            m_root.style.display = DisplayStyle.Flex;
            m_activePane.HostStepBar(m_stepBar);
            m_activePane.Open(usage, m_settings.LinearStep);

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
            m_prompt.Close();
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
    }
}
