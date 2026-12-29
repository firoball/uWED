using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Creates the frames of a Texture from its Bmaps: one image per cycle for one side, or for a Sky
    /// Texture one panorama per cycle with all sides side by side. The caller owns the images and releases
    /// them with BitmapSheets.Release. Raises Invalidated when frames built earlier are out of date.
    /// </summary>
    public static class TextureFrames
    {
        /// <summary>Raised when the Texture, a Bmap or a Palette changed, so frames created earlier are stale.</summary>
        public static event Action Invalidated;

        internal static void RaiseInvalidated() => Invalidated?.Invoke();

        /// <summary>Creates the frames of texture for side (ignored for a Sky Texture).</summary>
        public static List<Texture2D> Create(TextureTemplate texture, int side)
        {
            var frames = new List<Texture2D>();
            if (texture.Bmaps == null)
                return frames;

            int sides = Mathf.Max(1, texture.Sides);
            side = Mathf.Clamp(side, 0, sides - 1);
            for (int cycle = 0; cycle < texture.Cycles; cycle++)
            {
                var image = texture.Sky ? CreatePanorama(texture, cycle, sides) : CreateSide(texture, side, cycle);
                if (image != null)
                    frames.Add(image);
            }

            return frames;
        }

        static Texture2D CreateSide(TextureTemplate texture, int side, int cycle)
        {
            int index = side * texture.Cycles + cycle;
            if (index >= texture.Bmaps.Count)
                return null;

            return BitmapCutouts.Create(texture.Bmaps[index], IsMirrored(texture, side));
        }

        static bool IsMirrored(TextureTemplate texture, int side)
            => texture.Mirror != null && side < texture.Mirror.Count && texture.Mirror[side];

        static Texture2D CreatePanorama(TextureTemplate texture, int cycle, int sides)
        {
            var parts = new List<Texture2D>();
            for (int side = 0; side < sides; side++)
            {
                var part = CreateSide(texture, side, cycle);
                if (part != null)
                    parts.Add(part);
            }

            if (parts.Count == 0)
                return null;

            int width = 0;
            int height = 0;
            foreach (var part in parts)
            {
                width += part.width;
                height = Mathf.Max(height, part.height);
            }

            var pixels = new Color32[width * height];
            int x = 0;
            foreach (var part in parts)
            {
                var source = part.GetPixels32();
                for (int y = 0; y < part.height; y++)
                    Array.Copy(source, y * part.width, pixels, y * width + x, part.width);

                x += part.width;
                BitmapSheets.Release(part);
            }

            return BitmapSheets.Build(width, height, pixels);
        }
    }
}
