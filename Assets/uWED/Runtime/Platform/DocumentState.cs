using System;

namespace uWED.Runtime.Platform
{
    /// <summary>
    /// The names of what is currently loaded: the script (project specific, may be empty) and the map.
    /// Loaders and dialogs set them, the statistics panel shows them. A single instance lives for the
    /// whole session.
    /// </summary>
    public sealed class DocumentState
    {
        public static DocumentState Instance { get; } = new DocumentState();

        string m_scriptName = string.Empty;
        string m_mapName = string.Empty;

        /// <summary>Raised when ScriptName or MapName changes.</summary>
        public event Action Changed;

        /// <summary>Name of the loaded script, empty if none.</summary>
        public string ScriptName
        {
            get => m_scriptName;
            set
            {
                value ??= string.Empty;
                if (m_scriptName == value)
                    return;
                m_scriptName = value;
                Changed?.Invoke();
            }
        }

        /// <summary>Name of the loaded or saved map, empty for a map that has no name yet.</summary>
        public string MapName
        {
            get => m_mapName;
            set
            {
                value ??= string.Empty;
                if (m_mapName == value)
                    return;
                m_mapName = value;
                Changed?.Invoke();
            }
        }

        /// <summary>True if no script is loaded and the map has no name: a newly created map.</summary>
        public bool IsUnnamedWithoutScript => m_scriptName.Length == 0 && m_mapName.Length == 0;
    }
}
