using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.UI.Textures;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Creates the frames of a Texture from its Bmaps: one image per cycle for one side, or for a Sky
    /// Texture one panorama per cycle with all sides side by side. A frame lasts as long as the Delay of
    /// its cycle. The caller owns the images and releases them with BitmapSheets.Release. Raises Invalidated when frames built earlier are out of date.
    /// </summary>
    public static class TextureFrames
    {
        /// <summary>Raised when the Texture, a Bmap or a Palette changed, so frames created earlier are stale.</summary>
        public static event Action Invalidated;

        internal static void RaiseInvalidated() => Invalidated?.Invoke();

        /// <summary>Creates the frames of texture for side (ignored for a Sky Texture).</summary>
        public static List<TextureFrame> Create(TextureTemplate texture, int side)
        {
            var frames = new List<TextureFrame>();
            if (texture.Bmaps == null)
                return frames;

            int sides = Mathf.Max(1, texture.Sides);
            side = Mathf.Clamp(side, 0, sides - 1);
            for (int cycle = 0; cycle < texture.Cycles; cycle++)
            {
                var image = texture.Sky ? CreatePanorama(texture, cycle, sides) : CreateSide(texture, side, cycle);
                if (image == null)
                    continue;

                int frameCycle = cycle;
                frames.Add(new TextureFrame(image, () => texture.FrameSeconds(frameCycle)));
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

            var panorama = BitmapSheets.SideBySide(parts);
            foreach (var part in parts)
                BitmapSheets.Release(part);

            return panorama;
        }
    }
}
