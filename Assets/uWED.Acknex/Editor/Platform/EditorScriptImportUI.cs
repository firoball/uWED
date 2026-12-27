using System.IO;
using System.Text;
using UnityEditor;
using uWED.Acknex.Runtime.Script;

namespace uWED.Acknex.Editor.Platform
{
    /// <summary>Script loading dialogs of the Unity Editor.</summary>
    public sealed class EditorScriptImportUI : IScriptImportUI
    {
        const int k_maxFailureLines = 12;

        static string s_directory = string.Empty;

        public string PickScriptFile()
        {
            string file = EditorUtility.OpenFilePanel("Load Acknex WDL script", s_directory, "wdl");
            if (!string.IsNullOrWhiteSpace(file))
                s_directory = Path.GetDirectoryName(file);
            return file;
        }

        public ScriptImportMode? AskImportMode(string scriptName, int existingCount)
        {
            int choice = EditorUtility.DisplayDialogComplex(
                "Load script",
                $"{existingCount} item(s) of '{scriptName}' already exist as Templates.\n\n" +
                "Keep: only add Templates that do not exist yet.\n" +
                "Override: replace existing Templates with the definitions of the script.\n" +
                "Templates that are not part of the script are never changed.",
                "Keep", "Cancel", "Override");

            switch (choice)
            {
                case 0: return ScriptImportMode.Keep;
                case 2: return ScriptImportMode.Override;
                default: return null;
            }
        }

        public void ShowResult(string scriptName, ScriptImportSummary summary)
        {
            EditorUtility.DisplayDialog($"Script loaded: {scriptName}", summary.ToText(), "OK");
        }

        public void ShowFailure(string scriptName, ScriptLog log)
        {
            var sb = new StringBuilder();
            int shown = 0;
            foreach (var message in log.Messages)
            {
                if (message.Level != ScriptMessageLevel.Error)
                    continue;
                if (shown++ >= k_maxFailureLines)
                    break;
                sb.AppendLine(message.Text);
            }
            if (sb.Length == 0)
                sb.Append("See the console for details.");
            EditorUtility.DisplayDialog($"Script could not be loaded: {scriptName}", sb.ToString().TrimEnd(), "OK");
        }
    }
}
