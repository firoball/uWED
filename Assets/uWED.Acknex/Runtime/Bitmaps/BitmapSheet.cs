namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>A decoded 8-bit image: one palette index per pixel, rows from top to bottom, and the
    /// palette stored in its file.</summary>
    public sealed class BitmapSheet
    {
        /// <summary>Number of bytes of a palette: 256 colors of red, green and blue.</summary>
        public const int PaletteSize = 768;

        public BitmapSheet(string path, int width, int height, byte[] indices, byte[] palette)
        {
            Path = path;
            Width = width;
            Height = height;
            Indices = indices;
            Palette = palette;
        }

        /// <summary>Full path of the file the image was read from.</summary>
        public string Path { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Palette index of each pixel, Width * Height entries.</summary>
        public byte[] Indices { get; }

        /// <summary>The palette of the file, PaletteSize bytes.</summary>
        public byte[] Palette { get; }
    }
}
