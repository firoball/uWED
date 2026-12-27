using System.Collections.Generic;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>Adds "Load script..." to the File menu.</summary>
    public sealed class AcknexFileMenuExtension : IFileMenuExtension
    {
        readonly List<FileMenuEntry> m_entries;

        public AcknexFileMenuExtension(AcknexScriptSession session)
        {
            m_entries = new List<FileMenuEntry> { new FileMenuEntry("Load script...", session.LoadScript) };
        }

        public IReadOnlyList<FileMenuEntry> Entries => m_entries;
    }
}
