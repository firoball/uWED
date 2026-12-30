using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Editor.Bootstrap;
using uWED.Runtime.UI.EventBus;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;
using uWED.Runtime.Editing;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>
    /// Base of the Unity Inspector for an Acknex asset: shows the property groups of the asset type's
    /// layout one under the other, using the same AcknexPropertyPanel as the Manipulator tabs. Edits go
    /// straight to the asset through a direct EditSession<AcknexAsset> (no Edit/Apply protection), each one
    /// recorded for Undo and marking the asset dirty. Edits are reported to the Template registry (when a
    /// subclass provides it), and changes made elsewhere reload the fields. A "Name" label shows the
    /// link name. A "Step" field (shown when there are property groups) sets the step of the float fields;
    /// its value is kept in EditorPrefs and shared by all Template Inspectors. A subclass names the layout
    /// of its Template type and, to offer the map highlight buttons, the kind of map data using it (see
    /// HighlightedDataType).
    /// </summary>
    public abstract class AcknexInspector : UnityEditor.Editor
    {
        const string StepPrefsKey = "uWED.Acknex::Editor::AssetInspector::FloatStep";
        const float DefaultFloatStep = 0.1f;
        const float MinFloatStep = 0.001f;
        const float StepFieldStep = 0.01f;
        const string BaseStyleSheetName = "ManipulatorBase";
        const string SectionTitleClass = "manip-section-title";
        const string HighlightText = "Highlight in Map";
        const string HighlightActiveText = "Highlighted";

        readonly List<AcknexPropertyPanel> m_panels = new();
        EditSession<AcknexAsset> m_session;
        Label m_nameLabel;
        NumberStepperField m_stepField;
        float m_step;
        Button m_highlightButton;
        VisualElement m_mapSection;
        Label m_usageLabel;
        EditorEventBus m_eventBus;
        bool m_highlighting;
        bool m_notifying;

        /// <summary>The registry of the inspected Template's type, or null if there is none. Edits are
        /// reported to it, and its changes reload the fields.</summary>
        protected virtual INamedAssetRegistry Registry => null;

        /// <summary>The property groups to show, in display order.</summary>
        protected abstract IReadOnlyList<AcknexPropertyGroup> Groups { get; }

        /// <summary>The kind of map data (Segment, Region, MapObject) whose instances use this Template type.
        /// Null (the default) shows no highlight buttons.</summary>
        protected virtual Type HighlightedDataType => null;

        /// <summary>Returns a test telling whether an instance of HighlightedDataType with the given name
        /// uses the inspected Template, or null if it can't be built.</summary>
        protected virtual Func<string, int, bool> CreateNameMatcher() => null;

        /// <summary>Text on the use of the inspected Template in the open map, shown below the highlight
        /// buttons. Null (the default) shows none.</summary>
        protected virtual string UsageText => null;

        /// <summary>Builds one titled panel per group, bound to a direct session on the inspected Template.</summary>
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            ApplyStyleSheets(root);

            var template = (AcknexAsset)target;
            m_session = new EditSession<AcknexAsset>(template, MarkDirty, direct: true);
            m_session.BeforeEdit += () => Undo.RecordObject(template, "Edit Template");

            m_step = Mathf.Max(EditorPrefs.GetFloat(StepPrefsKey, DefaultFloatStep), MinFloatStep);

            m_mapSection = null;
            if (HighlightedDataType != null)
                root.Add(BuildMapSection());
            root.Add(BuildNameRow());
            if (Groups.Count > 0 && ShowsStepField)
                root.Add(BuildStepRow());
            root.Add(BuildSeparator());

            m_panels.Clear();
            foreach (var group in Groups)
            {
                var title = new Label(group.Title);
                title.AddToClassList(SectionTitleClass);
                root.Add(title);

                var panel = new AcknexPropertyPanel(target.GetType(), group);
                panel.SetStep(m_step);
                panel.Bind(m_session);
                root.Add(panel);
                m_panels.Add(panel);
            }

            root.RegisterCallback<AttachToPanelEvent>(_ => Subscribe());
            root.RegisterCallback<DetachFromPanelEvent>(_ => Unsubscribe());
            return root;
        }

        VisualElement BuildNameRow()
        {
            var row = new VisualElement();
            row.AddToClassList("manip-readonly-row");

            var label = new Label("Name");
            label.AddToClassList("manip-readonly-label");
            row.Add(label);

            m_nameLabel = new Label(((AcknexAsset)target).Name);
            m_nameLabel.AddToClassList("manip-readonly-value");
            row.Add(m_nameLabel);
            return row;
        }

        // Assets have no float properties, so the step of float fields is only offered for Templates.
        bool ShowsStepField => !(target is uWED.Acknex.Runtime.Model.Assets.FileAsset || target is uWED.Acknex.Runtime.Model.Assets.Palette);

        VisualElement BuildStepRow()
        {
            var row = new VisualElement();
            row.AddToClassList("manip-field-row");

            var label = new Label("Step");
            label.AddToClassList("manip-field-label");
            row.Add(label);

            m_stepField = new NumberStepperField { Step = StepFieldStep, Value = m_step };
            m_stepField.ValueChanged += OnStepChanged;
            row.Add(m_stepField);
            return row;
        }

        static VisualElement BuildSeparator()
        {
            var separator = new VisualElement();
            separator.style.height = 1;
            separator.style.marginTop = 4;
            separator.style.marginBottom = 6;
            separator.style.backgroundColor = new Color(1f, 1f, 1f, 0.15f);
            return separator;
        }

        void OnStepChanged(float value)
        {
            m_step = Mathf.Max(value, MinFloatStep);
            if (!Mathf.Approximately(m_step, value))
                m_stepField.Value = m_step;

            EditorPrefs.SetFloat(StepPrefsKey, m_step);
            foreach (var panel in m_panels)
                panel.SetStep(m_step);
        }

        /// <summary>The highlight buttons and the usage text, shown only while the uWED window is open.</summary>
        VisualElement BuildMapSection()
        {
            m_mapSection = new VisualElement();
            m_mapSection.style.display = DisplayStyle.None;
            m_mapSection.Add(BuildHighlightRow());

            m_usageLabel = new Label();
            m_mapSection.Add(m_usageLabel);
            m_mapSection.Add(BuildSeparator());
            return m_mapSection;
        }

        void OnEditorOpened()
        {
            UnsubscribeMap();
            m_eventBus = EditorEventBus.Instance;
            m_eventBus.MapChanged.Subscribe(OnMapChanged);

            m_mapSection.style.display = DisplayStyle.Flex;
            RefreshUsage();
        }

        void OnEditorClosed()
        {
            UnsubscribeMap();
            m_mapSection.style.display = DisplayStyle.None;
            SetHighlighting(false);
        }

        void UnsubscribeMap()
        {
            m_eventBus?.MapChanged.Unsubscribe(OnMapChanged);
            m_eventBus = null;
        }

        void OnMapChanged(MapChangedArgs args) => RefreshUsage();

        void RefreshUsage()
        {
            string text = UsageText;
            m_usageLabel.text = text ?? string.Empty;
            m_usageLabel.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        VisualElement BuildHighlightRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 6;

            m_highlightButton = BuildButton(HighlightText, HighlightInMap);
            row.Add(m_highlightButton);
            row.Add(BuildButton("Clear highlight", ClearHighlight));
            SetHighlighting(m_highlighting);
            return row;
        }

        static Button BuildButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
            return button;
        }

        void HighlightInMap()
        {
            var matcher = CreateNameMatcher();
            if (matcher == null)
                return;

            EditorEntryPoint.HighlightObjects(HighlightedDataType, matcher);
            SetHighlighting(true);
        }

        void ClearHighlight()
        {
            EditorEntryPoint.ClearHighlights();
            SetHighlighting(false);
        }

        void SetHighlighting(bool highlighting)
        {
            m_highlighting = highlighting;
            if (m_highlightButton == null)
                return;

            m_highlightButton.text = highlighting ? HighlightActiveText : HighlightText;
            m_highlightButton.EnableInClassList(AcknexManipulatorStyles.TemplateBarButtonActive, highlighting);
        }

        /// <summary>Removes a highlight this Inspector set when it goes away, e.g. when another asset is selected.</summary>
        void OnDisable()
        {
            if (m_highlighting)
                ClearHighlight();
        }

        /// <summary>Marks the asset for saving by Unity and tells the registry; this Inspector's own fields
        /// are not reloaded for its own notification.</summary>
        void MarkDirty(AcknexAsset asset)
        {
            asset.IsGenerated = false;
            EditorUtility.SetDirty(asset);
            Notify(asset);
        }

        void Notify(AcknexAsset asset)
        {
            m_notifying = true;
            Registry?.NotifyChanged(asset);
            m_notifying = false;
        }

        void Subscribe()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
            var registry = Registry;
            if (registry != null)
                registry.AssetChanged += OnAssetChanged;

            if (m_mapSection == null)
                return;

            EditorEntryPoint.Opened += OnEditorOpened;
            EditorEntryPoint.Closed += OnEditorClosed;
            if (EditorEntryPoint.IsOpen)
                OnEditorOpened();
        }

        void Unsubscribe()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            var registry = Registry;
            if (registry != null)
                registry.AssetChanged -= OnAssetChanged;

            EditorEntryPoint.Opened -= OnEditorOpened;
            EditorEntryPoint.Closed -= OnEditorClosed;
            UnsubscribeMap();
        }

        void OnUndoRedo()
        {
            RefreshPanels();
            Notify((AcknexAsset)target);
        }

        void OnAssetChanged(NamedAsset changed)
        {
            if (!m_notifying && changed == target)
                RefreshPanels();
        }

        void RefreshPanels()
        {
            m_nameLabel.text = ((AcknexAsset)target).Name;
            foreach (var panel in m_panels)
                panel.Refresh();
        }

        static void ApplyStyleSheets(VisualElement root)
        {
            var baseStyleSheet = Resources.Load<StyleSheet>(BaseStyleSheetName);
            if (baseStyleSheet != null)
                root.styleSheets.Add(baseStyleSheet);
            else
                Debug.LogWarning($"AcknexInspector: could not load '{BaseStyleSheetName}' from a Resources folder.");

            AcknexManipulatorStyles.ApplyTo(root);
        }
    }
}
