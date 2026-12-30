using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// The AssetWindow's content for one asset type, type-erased so the window can drive every type the
    /// same way.
    /// </summary>
    public interface IAssetPane
    {
        /// <summary>Name of the asset type.</summary>
        string Caption { get; }

        /// <summary>The asset browser.</summary>
        VisualElement ListSide { get; }

        /// <summary>The title, Name row and editor of the selected asset.</summary>
        VisualElement DetailSide { get; }

        /// <summary>True while the selected asset has edits that are not applied yet.</summary>
        bool IsDirty { get; }

        /// <summary>Raised with a message for the window's status line.</summary>
        event Action<string> StatusChanged;

        /// <summary>Raised when IsDirty may have changed.</summary>
        event Action DirtyChanged;

        /// <summary>Raised when the pane needs the user to choose: a message and the choices to offer.</summary>
        event Action<string, IReadOnlyList<ConfirmOption>> PromptRequested;

        /// <summary>Starts a session on the open map described by usage, with linearStep as the step of the
        /// float fields. Selects the first asset.</summary>
        void Open(IMapUsageProvider usage, float linearStep);

        /// <summary>Ends the session, discarding pending edits.</summary>
        void Close();

        /// <summary>Sets the step of the float fields.</summary>
        void SetStep(float step);

        /// <summary>Places the window's step bar above the editor.</summary>
        void HostStepBar(VisualElement bar);

        /// <summary>Applies the pending edits of the selected asset.</summary>
        void Apply();

        /// <summary>Drops the pending edits of the selected asset.</summary>
        void Discard();

        /// <summary>Runs proceed right away, or after the user applied or discarded the pending edits.
        /// Does nothing if the user cancels.</summary>
        void RequestLeave(Action proceed);
    }
}
