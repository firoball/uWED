using System;
using System.Reflection;
using UnityEngine;

namespace uWED.Runtime.Editing
{
    /// <summary>The state of an EditSession, independent of the asset type.</summary>
    public interface IEditSession
    {
        /// <summary>The shared asset the session edits.</summary>
        ScriptableObject OriginalAsset { get; }

        /// <summary>The object fields read and write: the working copy while editing, otherwise the original.</summary>
        ScriptableObject CurrentAsset { get; }

        /// <summary>True while the asset can be edited.</summary>
        bool IsEditing { get; }

        /// <summary>True if there are edits that are not applied yet.</summary>
        bool IsDirty { get; }

        /// <summary>Raised when editing begins or ends.</summary>
        event Action StateChanged;

        /// <summary>Raised when a field changed the current object.</summary>
        event Action Edited;

        /// <summary>Registers a property whose value Apply writes to the original.</summary>
        void Track(PropertyInfo property);

        /// <summary>Called by a field just before it changes the current object.</summary>
        void NotifyEditing();

        /// <summary>Called by a field after it changed the current object.</summary>
        void NotifyEdited();

        /// <summary>Starts editing.</summary>
        void BeginEdit();

        /// <summary>Writes the edits to the original and ends editing.</summary>
        void Apply();

        /// <summary>Drops the edits and ends editing.</summary>
        void Discard();
    }
}
