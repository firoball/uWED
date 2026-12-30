using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Template window content for one asset type. A Template used by no instance in the open map is
    /// greyed out and can be renamed or deleted; a rename also updates the Actor Templates targeting it by
    /// name. The selected Template's properties are edited in the same tabs the Manipulators show, always
    /// in edit mode.
    /// </summary>
    /// <typeparam name="T">The asset type.</typeparam>
    internal class AcknexPane<T> : AssetPane<T> where T : AcknexAsset
    {
        static readonly IReadOnlyDictionary<string, int> s_noCounts = new Dictionary<string, int>();

        readonly Type m_dataType;
        readonly ITemplateUsage<T> m_usage;
        readonly AcknexTabSet<T> m_tabs;
        readonly TabView m_tabView;
        readonly Func<string, string, int> m_onRenamed;
        readonly string m_usageNoun;
        readonly Func<int, bool> m_typeFilter;
        readonly bool m_usageTracked;

        IReadOnlyDictionary<string, int> m_countByName = s_noCounts;

        /// <inheritdoc/>
        public override bool IsDirty => m_tabs != null && m_tabs.IsDirty;

        /// <summary>Builds the pane for the Templates of registry. dataType is the map data whose instances
        /// use them, groups lays out the property tabs (none for a Template that only has a Name),
        /// rowBuilder builds the detail row of a Template. onRenamed, if given, is called with the old and
        /// new Name after a rename and returns how many Actor Templates it updated. typeFilter, if given,
        /// restricts the usage counts to map data whose TypeId passes it (several Template types can share
        /// one kind of map data). With usageTracked false, or without a
        /// usage (assets that are no Templates), the map's use of the Templates is unknown: no
        /// Template is greyed out and none can be renamed or deleted.</summary>
        public AcknexPane(string caption, Type dataType, NamedAssetRegistry<T> registry, ITemplateUsage<T> usage,
            IReadOnlyList<AcknexPropertyGroup> groups, string usageNoun, Func<T, VisualElement> rowBuilder,
            Func<string, string, int> onRenamed = null, Func<int, bool> typeFilter = null, bool usageTracked = true)
            : base(caption, registry, rowBuilder, "Template")
        {
            m_dataType = dataType;
            m_usage = usage;
            m_usageNoun = usageNoun;
            m_onRenamed = onRenamed;
            m_typeFilter = typeFilter;
            m_usageTracked = usageTracked && usage != null;

            if (groups.Count == 0)
            {
                var note = new Label("This Template has no properties besides its Name.");
                note.AddToClassList(NoteClass);
                AddEditor(note);
                return;
            }

            m_tabs = new AcknexTabSet<T>(registry, usage, groups, usageNoun);
            m_tabs.DirtyChanged += NotifyDirtyChanged;

            m_tabView = new TabView();
            m_tabView.AddToClassList("manip-tabview");
            foreach (var tab in m_tabs.Tabs)
            {
                m_tabView.Add(tab);
                ExcludeBarButtonsFromFocusOrder(tab);
            }

            AddEditor(m_tabView);
        }

        /// <inheritdoc/>
        public override void Apply()
        {
            m_tabs?.Apply();
            m_tabs?.BeginEdit();
        }

        /// <inheritdoc/>
        public override void Discard()
        {
            m_tabs?.Discard();
            m_tabs?.BeginEdit();
        }

        protected override void OnOpening(IMapUsageProvider usage)
        {
            m_countByName = (m_usageTracked ? usage.GetNameCounts(m_dataType, m_typeFilter) : null) ?? s_noCounts;
            if (m_tabView != null)
                m_tabView.selectedTabIndex = 0;
        }

        protected override void OnClosing() => m_tabs?.Discard();

        protected override void OnStepChanged(float step)
        {
            if (m_tabs == null)
                return;

            foreach (var tab in m_tabs.Tabs)
                tab.SetStep(step);
        }

        protected override void BindEditor(T template)
        {
            m_tabs?.Bind(template, template?.Name, m_usageTracked ? m_countByName : null, Step);
            if (template != null)
                m_tabs?.BeginEdit();
        }

        protected override bool CanRename(T template, out string note)
        {
            if (!m_usageTracked)
            {
                note = $"The use of {Caption} Templates in the map is not tracked yet, so they can't be renamed or deleted here.";
                return false;
            }

            if (m_usage.IsDefault(template))
            {
                note = "The default Template can't be renamed or deleted.";
                return false;
            }

            int users = m_usage.CountUsers(m_countByName, template);
            if (users > 0)
            {
                note = $"Used by {users} {m_usageNoun}{(users == 1 ? string.Empty : "s")} in the open map, so it can't be renamed or deleted.";
                return false;
            }

            note = "Not used in the open map. Other maps or scripts may still use this name.";
            return true;
        }

        protected override bool IsUnused(T template) => m_usageTracked && m_usage.CountUsers(m_countByName, template) == 0;

        protected override string DeleteMessage(T template)
            => base.DeleteMessage(template) + " Maps or scripts other than the open map may still use this name.";

        protected override string OnRenamed(string oldName, T template)
        {
            int updated = m_onRenamed?.Invoke(oldName, template.Name) ?? 0;
            return updated > 0
                ? $" Updated the Target of {updated} Actor Template{(updated == 1 ? string.Empty : "s")}."
                : string.Empty;
        }

        // The Template's own Edit, Apply, Discard and Clone & Edit buttons are hidden in this window; keep
        // them out of the Tab order as well.
        static void ExcludeBarButtonsFromFocusOrder(AcknexTab tab)
        {
            tab.Query<Button>()
                .Where(button => button.parent != null && button.parent.ClassListContains(SharedEditBar.ButtonRowClass))
                .ForEach(button => button.focusable = false);
        }
    }
}
