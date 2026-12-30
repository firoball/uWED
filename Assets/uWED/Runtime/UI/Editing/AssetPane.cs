using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// AssetWindow content for one asset type: a filterable list of the registry's assets and, for the
    /// selected one, its title and a Name row with Rename, Clone and Delete, which are possible while
    /// nothing is pending. A derived class adds the editor with AddEditor and restricts renaming and
    /// deleting with CanRename.
    /// </summary>
    /// <typeparam name="T">The asset type.</typeparam>
    public abstract class AssetPane<T> : IAssetPane where T : NamedAsset
    {
        /// <summary>Muted note line.</summary>
        protected const string NoteClass = "manip-asset-note";

        const string DetailClass = "manip-asset-detail";
        const string TitleClass = "manip-asset-title";
        const string FieldRowClass = "manip-asset-field-row";
        const string ButtonClass = "manip-asset-button";
        const string UnusedRowClass = "manip-asset-row-unused";
        // Position in DetailSide after the title, the Name row and the note.
        const int StepBarIndex = 3;

        readonly Func<T, VisualElement> m_rowBuilder;
        readonly NamedAssetBrowser<T> m_browser;
        readonly Label m_title;
        readonly TextField m_nameField;
        readonly Button m_renameButton;
        readonly Button m_cloneButton;
        readonly Button m_deleteButton;
        readonly Label m_renameNote;

        /// <summary>The registry whose assets are listed.</summary>
        protected NamedAssetRegistry<T> Registry { get; }

        /// <summary>The selected asset, or null.</summary>
        protected T Selected { get; private set; }

        /// <summary>The step of the float fields.</summary>
        protected float Step { get; private set; }

        /// <summary>Names one asset of this pane in messages.</summary>
        protected string ItemNoun { get; }

        /// <inheritdoc/>
        public string Caption { get; }

        /// <inheritdoc/>
        public VisualElement ListSide { get; } = new() { style = { flexGrow = 1, minHeight = 0, flexDirection = FlexDirection.Column } };

        /// <inheritdoc/>
        public VisualElement DetailSide { get; } = new() { style = { flexGrow = 1, minHeight = 0, flexDirection = FlexDirection.Column } };

        /// <inheritdoc/>
        public virtual bool IsDirty => false;

        /// <inheritdoc/>
        public event Action<string> StatusChanged;

        /// <inheritdoc/>
        public event Action DirtyChanged;

        /// <inheritdoc/>
        public event Action<string, IReadOnlyList<ConfirmOption>> PromptRequested;

        /// <summary>Builds the pane for the assets of registry. rowBuilder builds the row of an asset.</summary>
        protected AssetPane(string caption, NamedAssetRegistry<T> registry, Func<T, VisualElement> rowBuilder, string itemNoun = "asset")
        {
            Caption = caption;
            Registry = registry;
            ItemNoun = itemNoun;
            m_rowBuilder = rowBuilder;

            m_browser = new NamedAssetBrowser<T>(registry, BuildRow, itemNoun);
            m_browser.SelectionChanged += OnBrowserSelectionChanged;
            m_browser.AddRequested += name => RequestLeave(() => CreateAsset(name));
            ListSide.Add(m_browser);

            DetailSide.AddToClassList(DetailClass);
            m_title = new Label();
            m_title.AddToClassList("manip-type-label");
            m_title.AddToClassList(TitleClass);
            DetailSide.Add(m_title);

            DetailSide.Add(BuildNameRow(out m_nameField, out m_renameButton, out m_cloneButton, out m_deleteButton));
            m_renameNote = new Label();
            m_renameNote.AddToClassList(NoteClass);
            DetailSide.Add(m_renameNote);
        }

        /// <summary>Appends editor below the Name row.</summary>
        protected void AddEditor(VisualElement editor) => DetailSide.Add(editor);

        /// <inheritdoc/>
        public void Open(IMapUsageProvider usage, float linearStep)
        {
            Registry.ListChanged -= OnListChanged;
            Registry.ListChanged += OnListChanged;
            OnOpening(usage);

            SetStep(linearStep);
            m_browser.ClearFilter();
            Select(FirstAsset());
        }

        /// <inheritdoc/>
        public void Close()
        {
            Registry.ListChanged -= OnListChanged;
            OnClosing();
        }

        /// <inheritdoc/>
        public void SetStep(float step)
        {
            Step = step;
            OnStepChanged(step);
        }

        /// <inheritdoc/>
        public void HostStepBar(VisualElement bar) => DetailSide.Insert(StepBarIndex, bar);

        /// <inheritdoc/>
        public virtual void Apply() { }

        /// <inheritdoc/>
        public virtual void Discard() { }

        /// <inheritdoc/>
        public void RequestLeave(Action proceed)
        {
            if (!IsDirty)
            {
                proceed();
                return;
            }

            PromptRequested?.Invoke($"'{Selected.Name}' has unsaved changes.", new[]
            {
                new ConfirmOption("Apply", () => { Apply(); proceed(); }),
                new ConfirmOption("Discard", () => { Discard(); proceed(); }),
                new ConfirmOption("Cancel", null),
            });
        }

        /// <summary>Called when the window opens this pane, before the first asset is selected.</summary>
        protected virtual void OnOpening(IMapUsageProvider usage) { }

        /// <summary>Called when the pane is closed.</summary>
        protected virtual void OnClosing() { }

        /// <summary>Called when the step of the float fields changes.</summary>
        protected virtual void OnStepChanged(float step) { }

        /// <summary>Called to show asset (null for none) in the editor.</summary>
        protected virtual void BindEditor(T asset) { }

        /// <summary>Whether asset may be renamed and deleted. note explains the answer below the Name row.</summary>
        protected virtual bool CanRename(T asset, out string note)
        {
            note = string.Empty;
            return true;
        }

        /// <summary>Whether the row of asset is greyed out.</summary>
        protected virtual bool IsUnused(T asset) => false;

        /// <summary>The question asked before asset is deleted.</summary>
        protected virtual string DeleteMessage(T asset)
            => $"Delete the {Caption} {ItemNoun} '{asset.Name}'? Its asset is removed and this can't be undone.";

        /// <summary>Called after asset was renamed from oldName. The returned text is appended to the status
        /// message.</summary>
        protected virtual string OnRenamed(string oldName, T asset) => string.Empty;

        /// <summary>Tells the pane that IsDirty may have changed.</summary>
        protected void NotifyDirtyChanged()
        {
            UpdateNameRow();
            DirtyChanged?.Invoke();
        }

        VisualElement BuildNameRow(out TextField field, out Button rename, out Button clone, out Button delete)
        {
            var row = new VisualElement();
            row.AddToClassList(FieldRowClass);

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

            rename = BuildRowButton("Rename", $"Give this {ItemNoun} the typed name", OnRenameClicked, row);
            clone = BuildRowButton("Clone", $"Create a copy of this {ItemNoun} under a generated name", OnCloneClicked, row);
            delete = BuildRowButton("Delete", $"Delete this {ItemNoun}", OnDeleteClicked, row);
            return row;
        }

        static Button BuildRowButton(string text, string tooltip, Action onClick, VisualElement parent)
        {
            var button = new Button(onClick) { text = text, tooltip = tooltip };
            button.AddToClassList(ButtonClass);
            parent.Add(button);
            return button;
        }

        VisualElement BuildRow(T asset)
        {
            var row = m_rowBuilder(asset);
            row.EnableInClassList(UnusedRowClass, IsUnused(asset));
            return row;
        }

        T FirstAsset() => Registry.Choices.Count > 0 ? Registry.Choices[0] : null;

        void Select(T asset)
        {
            m_browser.Select(asset);
            Bind(asset);
        }

        void Bind(T asset)
        {
            Selected = asset;
            BindEditor(asset);
            NotifyDirtyChanged();
        }

        void OnBrowserSelectionChanged(T target)
        {
            if (!IsDirty)
            {
                Bind(target);
                return;
            }

            m_browser.Select(Selected);
            RequestLeave(() => Select(target));
        }

        void UpdateNameRow()
        {
            bool hasAsset = Selected != null;
            m_title.text = hasAsset ? $"{Caption}: {Selected.Name}" : Caption;
            m_nameField.SetValueWithoutNotify(hasAsset ? Selected.Name : string.Empty);

            string note = string.Empty;
            bool allowed = hasAsset && CanRename(Selected, out note);
            bool settled = hasAsset && !IsDirty;
            m_nameField.SetEnabled(settled && allowed);
            m_renameButton.SetEnabled(settled && allowed);
            m_deleteButton.SetEnabled(settled && allowed);
            m_cloneButton.SetEnabled(settled);

            m_renameNote.text = hasAsset && !settled ? "Apply or discard the pending edits to rename, clone or delete." : note;
        }

        void OnListChanged()
        {
            Select(Selected != null && Registry.Choices.Contains(Selected) ? Selected : FirstAsset());
        }

        void CreateAsset(string name)
        {
            if (Registry.IsNameTaken(name))
            {
                StatusChanged?.Invoke(TakenMessage(name));
                return;
            }

            var created = Registry.Create(name);
            StatusChanged?.Invoke($"Created {Caption} {ItemNoun} '{created.Name}'.");
            m_browser.ClearFilter();
            Select(created);
        }

        void OnRenameClicked()
        {
            if (Selected == null)
                return;

            string oldName = Selected.Name;
            string newName = NameSanitizer.Sanitize(m_nameField.value);
            if (string.IsNullOrEmpty(newName) || newName == oldName)
            {
                m_nameField.SetValueWithoutNotify(oldName);
                return;
            }

            if (Registry.IsNameTaken(newName))
            {
                StatusChanged?.Invoke(TakenMessage(newName));
                return;
            }

            var asset = Selected;
            Registry.Rename(asset, newName);
            string message = $"Renamed '{oldName}' to '{newName}'." + OnRenamed(oldName, asset);
            Debug.Log(message);
            StatusChanged?.Invoke(message);
        }

        string TakenMessage(string name)
            => Registry.ByName.ContainsKey(name)
                ? $"A {Caption} {ItemNoun} named '{name}' already exists."
                : $"'{name}' is already used by a {ItemNoun} of another type.";

        void OnCloneClicked()
        {
            if (Selected == null)
                return;

            var clone = Registry.Clone(Selected, null);
            Select(clone);
            StatusChanged?.Invoke($"Cloned to '{clone.Name}'.");
        }

        void OnDeleteClicked()
        {
            if (Selected == null || !CanRename(Selected, out _))
                return;

            var asset = Selected;
            PromptRequested?.Invoke(DeleteMessage(asset), new[]
            {
                new ConfirmOption("Delete", () => DeleteAsset(asset)),
                new ConfirmOption("Cancel", null),
            });
        }

        void DeleteAsset(T asset)
        {
            if (!CanRename(asset, out _))
                return;

            string name = asset.Name;
            Registry.Delete(asset);

            string message = $"Deleted {Caption} {ItemNoun} '{name}'.";
            Debug.Log(message);
            StatusChanged?.Invoke(message);
        }
    }
}
