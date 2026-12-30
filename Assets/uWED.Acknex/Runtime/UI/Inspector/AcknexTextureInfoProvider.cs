using System;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Textures;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.UI.Inspector
{
    /// <summary>
    /// Finds the textures of map items through their Templates: a Segment's Wall Template, a Region's
    /// Region Template, a Thing's or Actor's Template (told apart by TypeId). An item's Template is the
    /// one its Name matches; an unnamed item uses the type's default Template. Acknex has one texture per
    /// Segment. Lookups never create Templates. TexturesChanged is raised whenever any Template or the
    /// Template lists change.
    /// </summary>
    public sealed class AcknexTextureInfoProvider : ITextureInfoProvider
    {
        readonly TemplateResolver<WallTemplate> m_wallResolver;
        readonly TemplateResolver<RegionTemplate> m_regionResolver;
        readonly TemplateResolver<ThingTemplate> m_thingResolver;
        readonly TemplateResolver<ActorTemplate> m_actorResolver;

        /// <inheritdoc/>
        public event Action TexturesChanged;

        /// <summary>Creates the provider over the Template registries and their resolvers.</summary>
        public AcknexTextureInfoProvider(
            NamedAssetRegistry<WallTemplate> wallRegistry, TemplateResolver<WallTemplate> wallResolver,
            NamedAssetRegistry<RegionTemplate> regionRegistry, TemplateResolver<RegionTemplate> regionResolver,
            NamedAssetRegistry<ThingTemplate> thingRegistry, TemplateResolver<ThingTemplate> thingResolver,
            NamedAssetRegistry<ActorTemplate> actorRegistry, TemplateResolver<ActorTemplate> actorResolver,
            NamedAssetRegistry<TextureTemplate> textureRegistry)
        {
            m_wallResolver = wallResolver;
            m_regionResolver = regionResolver;
            m_thingResolver = thingResolver;
            m_actorResolver = actorResolver;

            Forward(wallRegistry);
            Forward(regionRegistry);
            Forward(thingRegistry);
            Forward(actorRegistry);
            Forward(textureRegistry);
        }

        /// <inheritdoc/>
        public SegmentTextures GetSegmentTextures(Segment segment)
        {
            var template = segment != null ? m_wallResolver.Find(segment.Name) : null;
            return new SegmentTextures(1, Describe(template?.Texture), default);
        }

        /// <inheritdoc/>
        public RegionTextures GetRegionTextures(Region region)
        {
            var template = region != null ? m_regionResolver.Find(region.Name) : null;
            return new RegionTextures(Describe(template?.Floor_tex), Describe(template?.Ceil_tex));
        }

        /// <inheritdoc/>
        public TextureInfo GetObjectTexture(MapObject mapObject)
        {
            if (mapObject == null)
                return default;

            BaseObjectTemplate template = (AcknexObjectType)mapObject.TypeId switch
            {
                AcknexObjectType.Thing => m_thingResolver.Find(mapObject.Name),
                AcknexObjectType.Actor => m_actorResolver.Find(mapObject.Name),
                _ => null,
            };
            return Describe(template?.Texture);
        }

        void Forward<T>(NamedAssetRegistry<T> registry) where T : AcknexAsset
        {
            registry.AssetChanged += _ =>
            {
                if (!registry.IsFlushing)
                    TexturesChanged?.Invoke();
            };
            registry.ListChanged += () => TexturesChanged?.Invoke();
        }

        static TextureInfo Describe(TextureTemplate texture)
        {
            if (texture == null)
                return default;

            return new TextureInfo(texture.Name, $"Scale {texture.Scale_x:0.###}/{texture.Scale_y:0.###}", texture);
        }
    }
}
