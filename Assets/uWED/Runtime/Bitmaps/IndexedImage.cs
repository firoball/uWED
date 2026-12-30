using UnityEngine;

namespace uWED.Runtime.Bitmaps
{
    /// <summary>An 8-bit image: one palette index per pixel, rows from top to bottom, and the palette
    /// stored in its file.</summary>
    public sealed class IndexedImage : SourceImage
    {
        /// <summary>Number of bytes of a palette: 256 colors of red, green and blue.</summary>
        public const int PaletteSize = 768;

        public IndexedImage(string path, int width, int height, byte[] indices, byte[] palette)
            : base(path, width, height)
        {
            Indices = indices;
            Palette = palette;
        }

        /// <summary>Palette index of each pixel, Width * Height entries.</summary>
        public byte[] Indices { get; }

        /// <summary>The palette of the file, PaletteSize bytes.</summary>
        public byte[] Palette { get; }

        /// <summary>Creates a texture of region in the palette of the file.</summary>
        public override Texture2D CreateTexture(RectInt region) => CreateTexture(region, Palette);

        /// <summary>Creates a texture of region in palette (PaletteSize bytes). Colors are opaque.</summary>
        public Texture2D CreateTexture(RectInt region, byte[] palette)
        {
            var pixels = new Color32[region.width * region.height];
            for (int y = 0; y < region.height; y++)
            {
                int row = (region.height - 1 - y) * region.width;
                int source = (region.y + y) * Width + region.x;
                for (int x = 0; x < region.width; x++)
                {
                    int index = Indices[source + x] * 3;
                    pixels[row + x] = new Color32(palette[index], palette[index + 1], palette[index + 2], 255);
                }
            }

            return SourceImages.Build(region.width, region.height, pixels);
        }
    }
}
