using System;
using UnityEditor;
using uWED.Editor.Bootstrap;
using uWED.Runtime.Core.Drawers;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Inspector;
using uWED.Runtime.UI.Manipulator;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Inspector;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;
using uWED.Acknex.Editor.Platform;
using uWED.Acknex.Runtime.Script;

namespace uWED.Acknex.Editor.Bootstrap
{
    /// <summary>
    /// Registers uWED.Acknex's Editor-side services with ServiceLocator.
    /// </summary>
    [InitializeOnLoad]
    public static class AcknexEditorBootstrap
    {
        const string AssetsRoot = "Assets/Map/Assets";

        static AcknexTemplateSynchronizer s_synchronizer;
        static readonly AcknexScriptSession s_scriptSession = new AcknexScriptSession();

        static AcknexEditorBootstrap()
        {
            TextureAnimationClock.PumpStarter = StartAnimationPump;
            EnsureInitialized();
        }

        static Action StartAnimationPump(Action tick)
        {
            EditorApplication.CallbackFunction callback = tick.Invoke;
            EditorApplication.update += callback;
            return () => EditorApplication.update -= callback;
        }

        /// <summary>
        /// Calls EditorBootstrap.EnsureInitialized() first, guaranteeing core's registration has run
        /// regardless of which [InitializeOnLoad] class Unity constructs first, then registers Acknex's
        /// own services the same self-healing way: by checking whether they're actually still present
        /// in ServiceLocator rather than a one-shot flag, so a later ServiceLocator.Clear() from
        /// anywhere gets repaired the next time this runs. Safe to call repeatedly. The single
        /// IAssetStorageService presence check guards every registration below, not just its own - they
        /// are only ever registered together in this one pass, so one implies the others are current too.
        /// ServiceLocator's registrations, and so each TemplateRegistry&lt;T&gt; instance, persist for the
        /// life of the Editor session - closing and reopening a uWED window runs this method again without
        /// a domain reload, so when everything is already registered this re-syncs the existing registries
        /// from disk (Reload(), in place - the same Choices list instance any already-open picker is bound
        /// to) rather than skipping outright, instead of building fresh ones the UI wouldn't be bound to.
        /// </summary>
        public static void EnsureInitialized()
        {
            EditorBootstrap.EnsureInitialized();

            if (ServiceLocator.TryGet<IAssetStorageService>(out _))
            {
                if (ServiceLocator.TryGet<TemplateRegistry<WallTemplate>>(out var existingWallTemplates))
                    existingWallTemplates.Reload();
                if (ServiceLocator.TryGet<TemplateRegistry<RegionTemplate>>(out var existingRegionTemplates))
                    existingRegionTemplates.Reload();
                if (ServiceLocator.TryGet<TemplateRegistry<ThingTemplate>>(out var existingThingTemplates))
                    existingThingTemplates.Reload();
                if (ServiceLocator.TryGet<TemplateRegistry<ActorTemplate>>(out var existingActorTemplates))
                    existingActorTemplates.Reload();
                if (ServiceLocator.TryGet<TemplateRegistry<WayTemplate>>(out var existingWayTemplates))
                    existingWayTemplates.Reload();
                if (ServiceLocator.TryGet<TemplateRegistry<TextureTemplate>>(out var existingTextureTemplates))
                    existingTextureTemplates.Reload();
                if (ServiceLocator.TryGet<AcknexAssetRegistries>(out var existingAssets))
                    existingAssets.Reload();
                return;
            }

            var storage = new EditorAssetStorageService();
            ServiceLocator.Register<IAssetStorageService>(storage);

            var wallTemplates = new TemplateRegistry<WallTemplate>(storage);
            var wallResolver = new TemplateResolver<WallTemplate>(wallTemplates);
            ServiceLocator.Register<TemplateRegistry<WallTemplate>>(wallTemplates);
            ServiceLocator.Register<TemplateResolver<WallTemplate>>(wallResolver);
            ServiceLocator.Register<ISegmentManipulatorProvider>(new AcknexSegmentManipulatorProvider(wallTemplates, wallResolver));

            var regionTemplates = new TemplateRegistry<RegionTemplate>(storage);
            var regionResolver = new TemplateResolver<RegionTemplate>(regionTemplates);
            ServiceLocator.Register<TemplateRegistry<RegionTemplate>>(regionTemplates);
            ServiceLocator.Register<TemplateResolver<RegionTemplate>>(regionResolver);
            ServiceLocator.Register<IRegionManipulatorProvider>(new AcknexRegionManipulatorProvider(regionTemplates, regionResolver));

            var thingTemplates = new TemplateRegistry<ThingTemplate>(storage);
            var thingResolver = new TemplateResolver<ThingTemplate>(thingTemplates);
            ServiceLocator.Register<TemplateRegistry<ThingTemplate>>(thingTemplates);
            ServiceLocator.Register<TemplateResolver<ThingTemplate>>(thingResolver);

            var actorTemplates = new TemplateRegistry<ActorTemplate>(storage);
            var actorResolver = new TemplateResolver<ActorTemplate>(actorTemplates);
            ServiceLocator.Register<TemplateRegistry<ActorTemplate>>(actorTemplates);
            ServiceLocator.Register<TemplateResolver<ActorTemplate>>(actorResolver);

            // Things and Actors are both MapObjects looked up by Name, so a Name belongs to one of them.
            thingTemplates.NameReserved = name => actorTemplates.ByName.ContainsKey(name);
            actorTemplates.NameReserved = name => thingTemplates.ByName.ContainsKey(name);

            var wayTemplates = new TemplateRegistry<WayTemplate>(storage);
            ServiceLocator.Register<TemplateRegistry<WayTemplate>>(wayTemplates);
            var wayResolver = new TemplateResolver<WayTemplate>(wayTemplates);
            ServiceLocator.Register<TemplateResolver<WayTemplate>>(wayResolver);
            ServiceLocator.Register<IWayManipulatorProvider>(new AcknexWayManipulatorProvider(wayTemplates, wayResolver));

            var textureTemplates = new TemplateRegistry<TextureTemplate>(storage);
            var textureResolver = new TemplateResolver<TextureTemplate>(textureTemplates);
            ServiceLocator.Register<TemplateRegistry<TextureTemplate>>(textureTemplates);
            ServiceLocator.Register<TemplateResolver<TextureTemplate>>(textureResolver);

            var assets = new AcknexAssetRegistries(new EditorAssetStorageService(AssetsRoot));
            ServiceLocator.Register(assets);
            ServiceLocator.Register(assets.Bmaps);
            ServiceLocator.Register(assets.Ovlys);
            ServiceLocator.Register(assets.Fonts);
            ServiceLocator.Register(assets.Flics);
            ServiceLocator.Register(assets.Models);
            ServiceLocator.Register(assets.Sounds);
            ServiceLocator.Register(assets.Musics);
            ServiceLocator.Register(assets.Palettes);
            ServiceLocator.Register(new TextureFrameService(textureTemplates, assets));

            ServiceLocator.Register<ITextureInfoProvider>(new AcknexTextureInfoProvider(
                wallTemplates, wallResolver, regionTemplates, regionResolver, thingTemplates, thingResolver,
                actorTemplates, actorResolver, textureTemplates));
            ServiceLocator.Register<IDefaultNameProvider>(new AcknexDefaultNameProvider());
            ServiceLocator.Register<IItemColorProvider>(new AcknexItemColorProvider());
            s_synchronizer = new AcknexTemplateSynchronizer(wallResolver, regionResolver, wayResolver, thingResolver, actorResolver);
            ServiceLocator.Register<IScriptImportUI>(new EditorScriptImportUI());
            ServiceLocator.Register<IFileMenuExtension>(new AcknexFileMenuExtension(s_scriptSession));
            ServiceLocator.Register<IMapObjectManipulatorProvider>(new AcknexMapObjectManipulatorProvider(thingTemplates, thingResolver, actorTemplates, actorResolver));
            ServiceLocator.Register<IManipulatorTypeProvider>(new AcknexManipulatorTypeProvider());
            ServiceLocator.Register<ITemplateWindowProvider>(new AcknexTemplateWindowProvider(
                wallTemplates, wallResolver, regionTemplates, regionResolver, thingTemplates, thingResolver,
                actorTemplates, actorResolver, wayTemplates, wayResolver, textureTemplates, textureResolver, assets));
        }
    }
}
