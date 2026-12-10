using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>One choice of a prompt the Template window shows: its button label and what choosing it does.</summary>
    internal readonly struct PromptOption
    {
        /// <summary>Caption of the choice's button.</summary>
        public string Label { get; }

        /// <summary>Called after the prompt closed because this choice was picked. May be null.</summary>
        public Action OnChosen { get; }

        /// <summary>Creates a choice labelled label that runs onChosen when picked.</summary>
        public PromptOption(string label, Action onChosen)
        {
            Label = label;
            OnChosen = onChosen;
        }
    }

    /// <summary>
    /// The Template window's content for one Template type, type-erased so the window can drive every
    /// type the same way.
    /// </summary>
    internal interface ITemplateTypePane
    {
        /// <summary>Name of the Template type, e.g. "Segment".</summary>
        string Caption { get; }

        /// <summary>The map data type whose instances use this type's Templates.</summary>
        Type DataType { get; }

        /// <summary>The Template browser.</summary>
        VisualElement ListSide { get; }

        /// <summary>The title, Name row and property tabs of the selected Template.</summary>
        VisualElement DetailSide { get; }

        /// <summary>True while the selected Template has edits that are not applied yet.</summary>
        bool IsDirty { get; }

        /// <summary>Raised with a message for the window's status line.</summary>
        event Action<string> StatusChanged;

        /// <summary>Raised when IsDirty may have changed.</summary>
        event Action DirtyChanged;

        /// <summary>Raised when the pane needs the user to choose: a message and the choices to offer.</summary>
        event Action<string, IReadOnlyList<PromptOption>> PromptRequested;

        /// <summary>Reads the usage counts of this type's Templates from the open map: the number of
        /// instances per name, for the map data whose TypeId passes the type's filter.</summary>
        IReadOnlyDictionary<string, int> ReadCounts(IMapUsageProvider usage);

        /// <summary>Starts a session: countByName is the number of instances per name in the open map,
        /// linearStep the step of the float fields. Selects the first Template.</summary>
        void Open(IReadOnlyDictionary<string, int> countByName, float linearStep);

        /// <summary>Ends the session, discarding pending edits.</summary>
        void Close();

        /// <summary>Sets the step of the float fields.</summary>
        void SetStep(float step);

        /// <summary>Places the window's step bar between the note and the property tabs.</summary>
        void HostStepBar(VisualElement bar);

        /// <summary>Applies the pending edits of the selected Template.</summary>
        void Apply();

        /// <summary>Drops the pending edits of the selected Template.</summary>
        void Discard();

        /// <summary>Runs proceed right away, or after the user applied or discarded the pending edits.
        /// Does nothing if the user cancels.</summary>
        void RequestLeave(Action proceed);
    }

    /// <summary>
    /// Template window content for one Template type. A filterable list shows the registered Templates
    /// ("New" creates an empty one) with the type's detail row, greyed when no instance in the open map
    /// uses the Template. The selected Template's properties are edited in the same tabs the Manipulators
    /// show, always in edit mode; Apply and Discard are offered by the window. A Template used by no
    /// instance in the open map can be renamed or deleted; a rename also updates the Actor Templates
    /// targeting it by name. Cloning, renaming and deleting are possible while nothing is pending.
    /// </summary>
    /// <typeparam name="T">The Template type.</typeparam>
    internal class TemplateTypePane<T> : ITemplateTypePane where T : TemplateAsset
    {
        // Position in DetailSide after the title, the Name row and the note.
        const int StepBarIndex = 3;
        static readonly IReadOnlyDictionary<string, int> s_noCounts = new Dictionary<string, int>();

        readonly TemplateRegistry<T> m_registry;
        readonly TemplateResolver<T> m_resolver;
        readonly TemplateTabSet<T> m_tabs;
        readonly TabView m_tabView;
        readonly Func<T, VisualElement> m_rowBuilder;
        readonly Func<string, string, int> m_onRenamed;
        readonly string m_usageNoun;
        readonly Func<int, bool> m_typeFilter;
        readonly bool m_usageTracked;
        readonly TemplateBrowser<T> m_browser;
        readonly Label m_title;
        readonly TextField m_nameField;
        readonly Button m_renameButton;
        readonly Button m_cloneButton;
        readonly Button m_deleteButton;
        readonly Label m_renameNote;

        IReadOnlyDictionary<string, int> m_countByName = s_noCounts;
        float m_step;
        T m_selected;

        /// <inheritdoc/>
        public string Caption { get; }

        /// <inheritdoc/>
        public Type DataType { get; }

        /// <inheritdoc/>
        public VisualElement ListSide { get; } = new() { style = { flexGrow = 1, minHeight = 0, flexDirection = FlexDirection.Column } };

        /// <inheritdoc/>
        public VisualElement DetailSide { get; } = new() { style = { flexGrow = 1, minHeight = 0, flexDirection = FlexDirection.Column } };

        /// <inheritdoc/>
        public bool IsDirty => m_tabs != null && m_tabs.IsDirty;

        /// <inheritdoc/>
        public event Action<string> StatusChanged;

        /// <inheritdoc/>
        public event Action DirtyChanged;

        /// <inheritdoc/>
        public event Action<string, IReadOnlyList<PromptOption>> PromptRequested;

        /// <summary>Builds the pane for the Templates of registry. groups lays out the property tabs (none
        /// for a Template that only has a Name), rowBuilder builds the detail row of a Template. onRenamed,
        /// if given, is called with the old and new Name after a rename and returns how many Actor
        /// Templates it updated. typeFilter, if given, restricts the usage counts to map data whose TypeId
        /// passes it (several Template types can share one kind of map data). With usageTracked false the
        /// map's use of the Templates is unknown: no Template is greyed out and none can be renamed or
        /// deleted.</summary>
        public TemplateTypePane(string caption, Type dataType, TemplateRegistry<T> registry, TemplateResolver<T> resolver,
            IReadOnlyList<TemplatePropertyGroup> groups, string usageNoun, Func<T, VisualElement> rowBuilder,
            Func<string, string, int> onRenamed = null, Func<int, bool> typeFilter = null, bool usageTracked = true)
        {
            m_typeFilter = typeFilter;
            m_usageTracked = usageTracked;
            Caption = caption;
            DataType = dataType;
            m_registry = registry;
            m_resolver = resolver;
            m_usageNoun = usageNoun;
            m_rowBuilder = rowBuilder;
            m_onRenamed = onRenamed;

            m_browser = new TemplateBrowser<T>(registry, BuildRow);
            m_browser.SelectionChanged += OnBrowserSelectionChanged;
            m_browser.AddRequested += name => RequestLeave(() => CreateTemplate(name));
            ListSide.Add(m_browser);

            DetailSide.AddToClassList(AcknexManipulatorStyles.TemplateDetail);
            m_title = new Label();
            m_title.AddToClassList("manip-type-label");
            m_title.AddToClassList(AcknexManipulatorStyles.TemplateTitle);
            DetailSide.Add(m_title);

            DetailSide.Add(BuildNameRow(out m_nameField, out m_renameButton, out m_cloneButton, out m_deleteButton));
            m_renameNote = new Label();
            m_renameNote.AddToClassList(AcknexManipulatorStyles.TemplateBarNote);
            DetailSide.Add(m_renameNote);

            if (groups.Count > 0)
            {
                m_tabs = new TemplateTabSet<T>(registry, resolver, groups, usageNoun);
                m_tabs.DirtyChanged += OnDirtyChanged;

                m_tabView = new TabView();
                m_tabView.AddToClassList("manip-tabview");
                foreach (var tab in m_tabs.Tabs)
                {
                    m_tabView.Add(tab);
                    ExcludeBarButtonsFromFocusOrder(tab);
                }

                DetailSide.Add(m_tabView);
            }
            else
            {
                var note = new Label("This Template has no properties besides its Name.");
                note.AddToClassList(AcknexManipulatorStyles.TemplateBarNote);
                DetailSide.Add(note);
            }
        }

        /// <inheritdoc/>
        public IReadOnlyDictionary<string, int> ReadCounts(IMapUsageProvider usage) => m_usageTracked ? usage.GetNameCounts(DataType, m_typeFilter) : s_noCounts;

        /// <inheritdoc/>
        public void Open(IReadOnlyDictionary<string, int> countByName, float linearStep)
        {
            m_countByName = countByName ?? s_noCounts;
            m_registry.ListChanged -= OnListChanged;
            m_registry.ListChanged += OnListChanged;
            if (m_tabView != null)
                m_tabView.selectedTabIndex = 0;

            SetStep(linearStep);
            m_browser.ClearFilter();
            Select(FirstTemplate());
        }

        /// <inheritdoc/>
        public void Close()
        {
            m_registry.ListChanged -= OnListChanged;
            m_tabs?.Discard();
        }

        /// <inheritdoc/>
        public void SetStep(float step)
        {
            m_step = step;
            if (m_tabs == null)
                return;

            foreach (var tab in m_tabs.Tabs)
                tab.SetStep(step);
        }

        /// <inheritdoc/>
        public void HostStepBar(VisualElement bar) => DetailSide.Insert(StepBarIndex, bar);

        /// <inheritdoc/>
        public void Apply()
        {
            m_tabs?.Apply();
            m_tabs?.BeginEdit();
        }

        /// <inheritdoc/>
        public void Discard()
        {
            m_tabs?.Discard();
            m_tabs?.BeginEdit();
        }

        /// <inheritdoc/>
        public void RequestLeave(Action proceed)
        {
            if (!IsDirty)
            {
                proceed();
                return;
            }

            PromptRequested?.Invoke($"'{m_selected.Name}' has unsaved changes.", new[]
            {
                new PromptOption("Apply", () => { Apply(); proceed(); }),
                new PromptOption("Discard", () => { Discard(); proceed(); }),
                new PromptOption("Cancel", null),
            });
        }

        // The Template's own Edit, Apply, Discard and Clone & Edit buttons are hidden in this window; keep
        // them out of the Tab order as well.
        static void ExcludeBarButtonsFromFocusOrder(TemplateTab tab)
        {
            tab.Query<Button>()
                .Where(button => button.parent != null && button.parent.ClassListContains(AcknexManipulatorStyles.TemplateBarButtons))
                .ForEach(button => button.focusable = false);
        }

        VisualElement BuildNameRow(out TextField field, out Button rename, out Button clone, out Button delete)
        {
            var row = new VisualElement();
            row.AddToClassList(AcknexManipulatorStyles.TemplateFieldRow);

            field = new TextField { label = "Name" };
            field.style.flexGrow = 1;
            var nameField = field;
            field.RegisterValueChangedCallback(evt =>
            {
                string sanitized = NameSanitizer.Sanitize(evt.newValue);
                if (sanitized != evt.newValue)
                    nameField.SetValueWithoutNotify(sanitized);
            });
            row.Add(field);

            rename = BuildRowButton("Rename", "Give this Template the typed name", OnRenameClicked, row);
            clone = BuildRowButton("Clone", "Create a copy of this Template under a generated name", OnCloneClicked, row);
            delete = BuildRowButton("Delete", "Delete this Template", OnDeleteClicked, row);
            return row;
        }

        static Button BuildRowButton(string text, string tooltip, Action onClick, VisualElement parent)
        {
            var button = new Button(onClick) { text = text, tooltip = tooltip };
            button.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
            parent.Add(button);
            return button;
        }

        VisualElement BuildRow(T template)
        {
            var row = m_rowBuilder(template);
            row.EnableInClassList(AcknexManipulatorStyles.TemplateRowUnused, IsUnused(template));
            return row;
        }

        bool IsUnused(T template) => m_usageTracked && m_resolver.CountUsers(m_countByName, template) == 0;

        bool IsDefault(T template) => template.Name == TemplateResolver<T>.DefaultName;

        bool CanDelete(T template) => template != null && !IsDefault(template) && IsUnused(template);

        T FirstTemplate() => m_registry.Choices.Count > 0 ? m_registry.Choices[0] : null;

        void Select(T template)
        {
            m_browser.Select(template);
            Bind(template);
        }

        void Bind(T template)
        {
            m_selected = template;
            m_tabs?.Bind(template, template?.Name, m_usageTracked ? m_countByName : null, m_step);
            if (template != null)
                m_tabs?.BeginEdit();

            UpdateNameRow();
            DirtyChanged?.Invoke();
        }

        void OnBrowserSelectionChanged(T target)
        {
            if (!IsDirty)
            {
                Bind(target);
                return;
            }

            m_browser.Select(m_selected);
            RequestLeave(() => Select(target));
        }

        void UpdateNameRow()
        {
            bool hasTemplate = m_selected != null;
            m_title.text = hasTemplate ? $"{Caption}: {m_selected.Name}" : Caption;
            m_nameField.SetValueWithoutNotify(hasTemplate ? m_selected.Name : string.Empty);

            int users = hasTemplate && m_usageTracked ? m_resolver.CountUsers(m_countByName, m_selected) : 0;
            bool isDefault = hasTemplate && IsDefault(m_selected);
            bool settled = hasTemplate && !IsDirty;
            bool canRename = settled && m_usageTracked && users == 0 && !isDefault;
            m_nameField.SetEnabled(canRename);
            m_renameButton.SetEnabled(canRename);
            m_deleteButton.SetEnabled(canRename);
            m_cloneButton.SetEnabled(settled);

            if (!hasTemplate)
                m_renameNote.text = string.Empty;
            else if (!settled)
                m_renameNote.text = "Apply or discard the pending edits to rename, clone or delete.";
            else if (!m_usageTracked)
                m_renameNote.text = $"The use of {Caption} Templates in the map is not tracked yet, so they can't be renamed or deleted here.";
            else if (isDefault)
                m_renameNote.text = "The default Template can't be renamed or deleted.";
            else if (users > 0)
                m_renameNote.text = $"Used by {users} {m_usageNoun}{(users == 1 ? string.Empty : "s")} in the open map, so it can't be renamed or deleted.";
            else
                m_renameNote.text = "Not used in the open map. Other maps or scripts may still use this name.";
        }

        void OnDirtyChanged()
        {
            UpdateNameRow();
            DirtyChanged?.Invoke();
        }

        void OnListChanged()
        {
            Select(m_selected != null && m_registry.Choices.Contains(m_selected) ? m_selected : FirstTemplate());
        }

        void CreateTemplate(string name)
        {
            if (m_registry.IsNameTaken(name))
            {
                StatusChanged?.Invoke(TakenMessage(name));
                return;
            }

            var created = m_registry.Create(name);
            StatusChanged?.Invoke($"Created {Caption} Template '{created.Name}'.");
            m_browser.ClearFilter();
            Select(created);
        }

        void OnRenameClicked()
        {
            if (m_selected == null)
                return;

            string oldName = m_selected.Name;
            string newName = NameSanitizer.Sanitize(m_nameField.value);
            if (string.IsNullOrEmpty(newName) || newName == oldName)
            {
                m_nameField.SetValueWithoutNotify(oldName);
                return;
            }

            if (m_registry.IsNameTaken(newName))
            {
                StatusChanged?.Invoke(TakenMessage(newName));
                return;
            }

            m_registry.Rename(m_selected, newName);
            int updated = m_onRenamed?.Invoke(oldName, newName) ?? 0;

            string message = $"Renamed '{oldName}' to '{newName}'.";
            if (updated > 0)
                message += $" Updated the Target of {updated} Actor Template{(updated == 1 ? string.Empty : "s")}.";
            Debug.Log(message);
            StatusChanged?.Invoke(message);
        }

        string TakenMessage(string name)
            => m_registry.ByName.ContainsKey(name)
                ? $"A {Caption} Template named '{name}' already exists."
                : $"'{name}' is already used by a Template of another type.";

        void OnCloneClicked()
        {
            if (m_selected == null)
                return;

            var clone = m_registry.Clone(m_selected, null);
            Select(clone);
            StatusChanged?.Invoke($"Cloned to '{clone.Name}'.");
        }

        void OnDeleteClicked()
        {
            if (m_selected == null || !CanDelete(m_selected))
                return;

            var template = m_selected;
            PromptRequested?.Invoke(
                $"Delete the {Caption} Template '{template.Name}'? Its asset is removed and this can't be undone. "
                + "Maps or scripts other than the open map may still use this name.",
                new[]
                {
                    new PromptOption("Delete", () => DeleteTemplate(template)),
                    new PromptOption("Cancel", null),
                });
        }

        void DeleteTemplate(T template)
        {
            if (!CanDelete(template))
                return;

            string name = template.Name;
            m_registry.Delete(template);

            string message = $"Deleted {Caption} Template '{name}'.";
            Debug.Log(message);
            StatusChanged?.Invoke(message);
        }
    }
}
