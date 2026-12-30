using System;
using UnityEditor;
using uWED.Editor.Bootstrap;
using uWED.Editor.Platform;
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
using uWED.Runtime.Registry;

namespace uWED.Acknex.Editor.Bootstrap
{
    /// <summary>
    /// Registers uWED.Acknex's Editor-side services with ServiceLocator.
    /// </summary>
    [InitializeOnLoad]
    public static class AcknexEditorBootstrap
    {
        const string TemplatesRoot = "Assets/Map/Templates";
        const string AssetsRoot = "Assets/Map/Assets";

        static AcknexTemplateSynchronizer s_synchronizer;
        static readonly AcknexScriptSession s_scriptSession = new AcknexScriptSession();

        static AcknexEditorBootstrap()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Calls EditorBootstrap.EnsureInitialized() first, guaranteeing core's registration has run
        /// regardless of which [InitializeOnLoad] class Unity constructs first, then registers Acknex's
        /// own services the same self-healing way: by checking whether they're actually still present
        /// in ServiceLocator rather than a one-shot flag, so a later ServiceLocator.Clear() from
        /// anywhere gets repaired the next time this runs. Safe to call repeatedly. The single
        /// IAssetStorageService presence check guards every registration below, not just its own - they
        /// are only ever registered together in this one pass, so one implies the others are current too.
        /// ServiceLocator's registrations, and so each NamedAssetRegistry&lt;T&gt; instance, persist for the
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
                if (ServiceLocator.TryGet<NamedAssetRegistry<WallTemplate>>(out var existingWallTemplates))
                    existingWallTemplates.Reload();
                if (ServiceLocator.TryGet<NamedAssetRegistry<RegionTemplate>>(out var existingRegionTemplates))
                    existingRegionTemplates.Reload();
                if (ServiceLocator.TryGet<NamedAssetRegistry<ThingTemplate>>(out var existingThingTemplates))
                    existingThingTemplates.Reload();
                if (ServiceLocator.TryGet<NamedAssetRegistry<ActorTemplate>>(out var existingActorTemplates))
                    existingActorTemplates.Reload();
                if (ServiceLocator.TryGet<NamedAssetRegistry<WayTemplate>>(out var existingWayTemplates))
                    existingWayTemplates.Reload();
                if (ServiceLocator.TryGet<NamedAssetRegistry<TextureTemplate>>(out var existingTextureTemplates))
                    existingTextureTemplates.Reload();
                if (ServiceLocator.TryGet<MediaRegistries>(out var existingAssets))
                    existingAssets.Reload();
                return;
            }

            var storage = new EditorAssetStorageService(TemplatesRoot);
            ServiceLocator.Register<IAssetStorageService>(storage);

            var wallTemplates = new NamedAssetRegistry<WallTemplate>(storage);
            var wallResolver = new TemplateResolver<WallTemplate>(wallTemplates);
            ServiceLocator.Register<NamedAssetRegistry<WallTemplate>>(wallTemplates);
            ServiceLocator.Register<TemplateResolver<WallTemplate>>(wallResolver);
            ServiceLocator.Register<ISegmentManipulatorProvider>(new AcknexSegmentManipulatorProvider(wallTemplates, wallResolver));

            var regionTemplates = new NamedAssetRegistry<RegionTemplate>(storage);
            var regionResolver = new TemplateResolver<RegionTemplate>(regionTemplates);
            ServiceLocator.Register<NamedAssetRegistry<RegionTemplate>>(regionTemplates);
            ServiceLocator.Register<TemplateResolver<RegionTemplate>>(regionResolver);
            ServiceLocator.Register<IRegionManipulatorProvider>(new AcknexRegionManipulatorProvider(regionTemplates, regionResolver));

            var thingTemplates = new NamedAssetRegistry<ThingTemplate>(storage);
            var thingResolver = new TemplateResolver<ThingTemplate>(thingTemplates);
            ServiceLocator.Register<NamedAssetRegistry<ThingTemplate>>(thingTemplates);
            ServiceLocator.Register<TemplateResolver<ThingTemplate>>(thingResolver);

            var actorTemplates = new NamedAssetRegistry<ActorTemplate>(storage);
            var actorResolver = new TemplateResolver<ActorTemplate>(actorTemplates);
            ServiceLocator.Register<NamedAssetRegistry<ActorTemplate>>(actorTemplates);
            ServiceLocator.Register<TemplateResolver<ActorTemplate>>(actorResolver);

            // Things and Actors are both MapObjects looked up by Name, so a Name belongs to one of them.
            thingTemplates.NameReserved = name => actorTemplates.ByName.ContainsKey(name);
            actorTemplates.NameReserved = name => thingTemplates.ByName.ContainsKey(name);

            var wayTemplates = new NamedAssetRegistry<WayTemplate>(storage);
            ServiceLocator.Register<NamedAssetRegistry<WayTemplate>>(wayTemplates);
            var wayResolver = new TemplateResolver<WayTemplate>(wayTemplates);
            ServiceLocator.Register<TemplateResolver<WayTemplate>>(wayResolver);
            ServiceLocator.Register<IWayManipulatorProvider>(new AcknexWayManipulatorProvider(wayTemplates, wayResolver));

            var textureTemplates = new NamedAssetRegistry<TextureTemplate>(storage);
            var textureResolver = new TemplateResolver<TextureTemplate>(textureTemplates);
            ServiceLocator.Register<NamedAssetRegistry<TextureTemplate>>(textureTemplates);
            ServiceLocator.Register<TemplateResolver<TextureTemplate>>(textureResolver);

            var assets = new MediaRegistries(new EditorAssetStorageService(AssetsRoot));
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
            ServiceLocator.Register<IRegionSurfaceProvider>(new AcknexRegionSurfaceProvider(regionResolver, thingResolver, actorResolver,
                regionTemplates, textureTemplates, thingTemplates, actorTemplates));
            s_synchronizer = new AcknexTemplateSynchronizer(wallResolver, regionResolver, wayResolver, thingResolver, actorResolver);
            ServiceLocator.Register<IScriptImportUI>(new EditorScriptImportUI());
            ServiceLocator.Register<IFileMenuExtension>(new AcknexFileMenuExtension(s_scriptSession));
            ServiceLocator.Register<IMapObjectManipulatorProvider>(new AcknexMapObjectManipulatorProvider(thingTemplates, thingResolver, actorTemplates, actorResolver));
            ServiceLocator.Register<IManipulatorTypeProvider>(new AcknexManipulatorTypeProvider());
            ServiceLocator.Register<IAssetWindowProvider>(new AcknexAssetWindowProvider(
                wallTemplates, wallResolver, regionTemplates, regionResolver, thingTemplates, thingResolver,
                actorTemplates, actorResolver, wayTemplates, wayResolver, textureTemplates, textureResolver, assets));
        }
    }
}
