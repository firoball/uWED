namespace uWED.Runtime.UI.Textures
{
    /// <summary>A texture as the editor's info displays show it. A default value means no texture.</summary>
    public readonly struct TextureInfo
    {
        /// <summary>The texture's name, or null.</summary>
        public string Name { get; }

        /// <summary>Additional one-line description (e.g. scale), or null.</summary>
        public string Details { get; }

        /// <summary>The image, or null if there is none.</summary>
        public ITextureSource Source { get; }

        /// <summary>Creates a texture description.</summary>
        public TextureInfo(string name, string details, ITextureSource source)
        {
            Name = name;
            Details = details;
            Source = source;
        }
    }

    /// <summary>The textures of a Segment. A format with one texture per Segment reports Count 1 and
    /// fills First only; one with a texture per side reports Count 2 (First: left, Second: right).</summary>
    public readonly struct SegmentTextures
    {
        /// <summary>Number of textures the format has per Segment: 1 or 2.</summary>
        public int Count { get; }

        /// <summary>The single texture, or the left side's.</summary>
        public TextureInfo First { get; }

        /// <summary>The right side's texture; unused when Count is 1.</summary>
        public TextureInfo Second { get; }

        /// <summary>Creates the textures of a Segment.</summary>
        public SegmentTextures(int count, TextureInfo first, TextureInfo second)
        {
            Count = count;
            First = first;
            Second = second;
        }
    }

    /// <summary>The textures of a Region.</summary>
    public readonly struct RegionTextures
    {
        /// <summary>The floor texture.</summary>
        public TextureInfo Floor { get; }

        /// <summary>The ceiling texture.</summary>
        public TextureInfo Ceiling { get; }

        /// <summary>Creates the textures of a Region.</summary>
        public RegionTextures(TextureInfo floor, TextureInfo ceiling)
        {
            Floor = floor;
            Ceiling = ceiling;
        }
    }
}
