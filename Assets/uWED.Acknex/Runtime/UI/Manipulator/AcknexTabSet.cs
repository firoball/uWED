using System;
using System.Collections.Generic;
using System.Linq;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Type-erased view of a AcknexTabSet&lt;T&gt;, so a Manipulator can drive the sets of several
    /// Template types the same way.
    /// </summary>
    internal interface IAcknexTabSet
    {
        /// <summary>The tabs of the set, in display order.</summary>
        IReadOnlyList<AcknexTab> Tabs { get; }

        /// <summary>Raised when a tab's "Clone &amp; Edit" button is pressed.</summary>
        event Action CloneRequested;

        /// <summary>Raised with true when editing begins and false when it ends or the set is rebound.</summary>
        event Action<bool> EditingChanged;

        /// <summary>True while the bound Template is being edited and a field differs from the saved value.</summary>
        bool IsDirty { get; }

        /// <summary>Raised when IsDirty may have changed: after an edit, Apply, Discard or rebinding.</summary>
        event Action DirtyChanged;

        /// <summary>Raised when the saved values of the bound Template changed: after Apply, or because
        /// something else (e.g. the Inspector) edited it.</summary>
        event Action Changed;

        /// <summary>The bound Template as the tabs show it: the working copy while editing, otherwise the
        /// saved Template; null without a bound Template.</summary>
        AcknexAsset CurrentTemplate { get; }

        /// <summary>Starts editing the bound Template. No effect without one.</summary>
        void BeginEdit();

        /// <summary>Applies pending edits to the bound Template. No effect when not editing.</summary>
        void Apply();

        /// <summary>Drops pending edits. No effect when not editing.</summary>
        void Discard();
    }

    /// <summary>
    /// The tabs of one asset type, built from a layout and bound to one edit session at a
    /// time: the one on the Template currently selected in the Manipulator's picker. Binding writes the
    /// Template's name and usage text ("used by N objects") into the tabs. When the bound Template is
    /// changed elsewhere the tabs reload their fields, unless they are editing it.
    /// </summary>
    /// <typeparam name="T">The asset type the tabs edit.</typeparam>
    internal class AcknexTabSet<T> : EditTabSet, IAcknexTabSet where T : AcknexAsset
    {
        readonly NamedAssetRegistry<T> m_registry;
        readonly ITemplateUsage<T> m_usage;
        readonly string m_usageNoun;
        readonly AcknexTab[] m_tabs;

        /// <inheritdoc/>
        public IReadOnlyList<AcknexTab> Tabs => m_tabs;

        /// <summary>Builds one tab per group. registry persists applied edits, usage (null for
        /// assets that are no Templates) and usageNoun produce the usage text.</summary>
        public AcknexTabSet(NamedAssetRegistry<T> registry, ITemplateUsage<T> usage, IReadOnlyList<AcknexPropertyGroup> groups, string usageNoun)
            : base(groups.Select(group => new AcknexTab(typeof(T), group)).ToArray<EditTab>())
        {
            m_registry = registry;
            m_usage = usage;
            m_usageNoun = usageNoun;
            m_tabs = EditTabs.Cast<AcknexTab>().ToArray();

            registry.AssetChanged += NotifyAssetChanged;
            foreach (var tab in m_tabs)
                tab.CloneRequested += () => CloneRequested?.Invoke();
        }

        /// <summary>Binds the tabs to a new session on template (null unbinds). openName is the name of the
        /// instance whose window is open and countByName the usage table of its kind (null if unknown);
        /// linearStep is the step of the float fields.</summary>
        public void Bind(T template, string openName, IReadOnlyDictionary<string, int> countByName, float linearStep)
        {
            var session = template != null ? new EditSession<AcknexAsset>(template, asset => m_registry.MarkDirty((T)asset)) : null;
            string title = template != null ? $"{template.Name} · {BuildUsageText(template, openName, countByName)}" : string.Empty;
            BindSession(session, title, linearStep);
        }

        /// <inheritdoc/>
        public AcknexAsset CurrentTemplate => Session?.CurrentAsset as AcknexAsset;

        /// <inheritdoc/>
        public event Action CloneRequested;

        /// <summary>"used by N objects": the instances in the map resolving to template. The open instance
        /// is counted too, even if it only gets this Template when its window is confirmed. Without a count
        /// table only a general sharing note can be shown.</summary>
        string BuildUsageText(T template, string openName, IReadOnlyDictionary<string, int> countByName)
        {
            if (countByName == null || m_usage == null)
                return $"shared by every {m_usageNoun} using this Template";

            int count = m_usage.CountUsers(countByName, template);
            if (!m_usage.Matches(openName, template))
                count++;

            return count == 1 ? $"used by 1 {m_usageNoun}" : $"used by {count} {m_usageNoun}s";
        }
    }
}
