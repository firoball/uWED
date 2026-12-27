using System;
using System.Collections.Generic;

namespace uWED.Runtime.Platform
{
    /// <summary>One extra entry of the File menu.</summary>
    public readonly struct FileMenuEntry
    {
        public FileMenuEntry(string label, Action invoke)
        {
            Label = label;
            Invoke = invoke;
        }

        public string Label { get; }
        public Action Invoke { get; }
    }

    /// <summary>
    /// Lets an extension add entries to the File menu, shown between "Save as..." and "Exit". Registered
    /// with ServiceLocator.
    /// </summary>
    public interface IFileMenuExtension
    {
        IReadOnlyList<FileMenuEntry> Entries { get; }
    }
}
