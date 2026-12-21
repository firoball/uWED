using System;
using uWED.Runtime.Core.Map.Model;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// Supplies the textures of map items to the editor's info displays. Map items carry no texture data
    /// of their own; a format-specific provider finds it (e.g. through a name-matched Template) and is
    /// registered in the ServiceLocator. Lookups run on every hover change, so they must be cheap and must
    /// not create anything. A missing texture is reported as a default TextureInfo, never as an error.
    /// </summary>
    public interface ITextureInfoProvider
    {
        /// <summary>Raised when what a lookup returns may have changed.</summary>
        event Action TexturesChanged;

        /// <summary>The textures of a Segment.</summary>
        SegmentTextures GetSegmentTextures(Segment segment);

        /// <summary>The floor and ceiling textures of a Region.</summary>
        RegionTextures GetRegionTextures(Region region);

        /// <summary>The texture of a MapObject.</summary>
        TextureInfo GetObjectTexture(MapObject mapObject);
    }

    /// <summary>Provider for formats without texture information: two empty textures per Segment, none
    /// elsewhere.</summary>
    public sealed class NullTextureInfoProvider : ITextureInfoProvider
    {
        /// <summary>The shared instance.</summary>
        public static readonly NullTextureInfoProvider Instance = new();

        /// <inheritdoc/>
        public event Action TexturesChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public SegmentTextures GetSegmentTextures(Segment segment) => new(2, default, default);

        /// <inheritdoc/>
        public RegionTextures GetRegionTextures(Region region) => default;

        /// <inheritdoc/>
        public TextureInfo GetObjectTexture(MapObject mapObject) => default;
    }
}
