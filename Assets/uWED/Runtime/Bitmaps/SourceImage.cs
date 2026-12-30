using UnityEngine;

namespace uWED.Runtime.Bitmaps
{
    /// <summary>A decoded image file. Regions are given in pixels with the origin at the top left.</summary>
    public abstract class SourceImage
    {
        protected SourceImage(string path, int width, int height)
        {
            Path = path;
            Width = width;
            Height = height;
        }

        /// <summary>Full path of the file the image was read from.</summary>
        public string Path { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>The region covering the whole image.</summary>
        public RectInt Bounds => new RectInt(0, 0, Width, Height);

        /// <summary>Creates a point filtered texture of the part inside region, which must lie inside the
        /// image. The caller releases it with SourceImages.Release.</summary>
        public abstract Texture2D CreateTexture(RectInt region);
    }
}
