using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Runtime.Editing;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Tabs bound to one edit session at a time. Binding a session discards the pending edits of the
    /// previous one.
    /// </summary>
    public abstract class EditTabSet
    {
        /// <summary>The tabs of the set, in display order.</summary>
        protected IReadOnlyList<EditTab> EditTabs { get; }

        /// <summary>The bound session, or null.</summary>
        protected IEditSession Session { get; private set; }

        /// <summary>Raised with true when editing begins and false when it ends or the set is rebound.</summary>
        public event Action<bool> EditingChanged;

        /// <summary>True while the bound asset is being edited and differs from its saved state.</summary>
        public bool IsDirty => Session != null && Session.IsEditing && Session.IsDirty;

        /// <summary>Raised when IsDirty may have changed: after an edit, Apply, Discard or rebinding.</summary>
        public event Action DirtyChanged;

        /// <summary>Raised when the saved values of the bound asset changed.</summary>
        public event Action Changed;

        /// <summary>Creates a set driving tabs.</summary>
        protected EditTabSet(IReadOnlyList<EditTab> tabs)
        {
            EditTabs = tabs;
        }

        /// <summary>Binds the tabs to session (null unbinds). title is shown in the bars, step is the step
        /// of the number fields.</summary>
        protected void BindSession(IEditSession session, string title, float step)
        {
            Discard();

            Session = session;
            if (session != null)
            {
                session.StateChanged += () => EditingChanged?.Invoke(Session != null && Session.IsEditing);
                session.StateChanged += () => DirtyChanged?.Invoke();
                session.Edited += () => DirtyChanged?.Invoke();
            }

            EditingChanged?.Invoke(false);
            DirtyChanged?.Invoke();

            foreach (var tab in EditTabs)
            {
                tab.SetStep(step);
                tab.Bind(session, title);
            }
        }

        /// <summary>Tells the set that asset was saved. If it is the bound one, the tabs reload their fields
        /// unless they are editing, and Changed is raised.</summary>
        protected void NotifyAssetChanged(ScriptableObject asset)
        {
            if (Session == null || asset != Session.OriginalAsset)
                return;

            if (!Session.IsEditing)
            {
                foreach (var tab in EditTabs)
                    tab.Refresh();
            }

            Changed?.Invoke();
        }

        /// <summary>Starts editing. No effect without a session.</summary>
        public void BeginEdit() => Session?.BeginEdit();

        /// <summary>Applies pending edits. No effect when not editing.</summary>
        public void Apply() => Session?.Apply();

        /// <summary>Drops pending edits. No effect when not editing.</summary>
        public void Discard() => Session?.Discard();
    }
}
