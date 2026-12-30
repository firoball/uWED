using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// Holds the script currently loaded and runs the "load script" workflow: pick a file, parse it,
    /// ask what to do with existing Templates, import, report. The parsed data stays available through
    /// Current, in the parser's structure, for later writing back to files.
    /// </summary>
    public sealed class AcknexScriptSession
    {
        /// <summary>The script loaded last, or null.</summary>
        public ScriptData Current { get; private set; }

        /// <summary>Runs the workflow with the host's UI. Does nothing if no IScriptImportUI is registered.</summary>
        public void LoadScript()
        {
            if (!ServiceLocator.TryGet<IScriptImportUI>(out var ui))
            {
                UnityEngine.Debug.LogError("AcknexScriptSession: no IScriptImportUI registered.");
                return;
            }

            string path = ui.PickScriptFile();
            if (string.IsNullOrWhiteSpace(path))
                return;

            var result = AcknexScriptLoader.Load(path);
            if (!result.Success)
            {
                ui.ShowFailure(System.IO.Path.GetFileName(path), result.Log);
                return;
            }

            var data = result.Data;
            AssetFileResolver.RootFolder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
            var importer = CreateImporter();

            int existing = importer.CountExisting(data);
            ScriptImportMode mode = ScriptImportMode.Keep;
            if (existing > 0)
            {
                var choice = ui.AskImportMode(data.Name, existing);
                if (choice == null)
                    return;
                mode = choice.Value;
            }

            var summary = importer.Import(data, mode, result.Log);
            Current = data;
            DocumentState.Instance.ScriptName = data.Name;

            result.Log.Info($"imported '{data.Name}' ({mode}): " + summary.ToText().Replace("\n", "; ")
                + $"; time: parse {result.ParseMilliseconds} ms, {summary.Timing}");
            ui.ShowResult(data.Name, summary);
        }

        static ScriptImporter CreateImporter()
        {
            ServiceLocator.TryGet<NamedAssetRegistry<TextureTemplate>>(out var textures);
            ServiceLocator.TryGet<NamedAssetRegistry<WallTemplate>>(out var walls);
            ServiceLocator.TryGet<NamedAssetRegistry<RegionTemplate>>(out var regions);
            ServiceLocator.TryGet<NamedAssetRegistry<ThingTemplate>>(out var things);
            ServiceLocator.TryGet<NamedAssetRegistry<ActorTemplate>>(out var actors);
            ServiceLocator.TryGet<NamedAssetRegistry<WayTemplate>>(out var ways);
            ServiceLocator.TryGet<MediaRegistries>(out var assets);
            ServiceLocator.TryGet<IMapUsageProvider>(out var usage);
            return new ScriptImporter(textures, walls, regions, things, actors, ways, assets, usage);
        }
    }
}
