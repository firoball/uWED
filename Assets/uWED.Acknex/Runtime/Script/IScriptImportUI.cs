namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// The user interaction of loading a script, implemented by the host (Unity Editor now, a
    /// standalone host later). Registered with ServiceLocator.
    /// </summary>
    public interface IScriptImportUI
    {
        /// <summary>Lets the user pick a WDL script; returns its full path, or null if cancelled.</summary>
        string PickScriptFile();

        /// <summary>Asks how to treat Templates that already exist. existingCount is the number of script
        /// items that exist as Templates. Returns null if the user cancels the import.</summary>
        ScriptImportMode? AskImportMode(string scriptName, int existingCount);

        /// <summary>Tells the user what the import did.</summary>
        void ShowResult(string scriptName, ScriptImportSummary summary);

        /// <summary>Tells the user that the script could not be loaded.</summary>
        void ShowFailure(string scriptName, ScriptLog log);
    }
}
