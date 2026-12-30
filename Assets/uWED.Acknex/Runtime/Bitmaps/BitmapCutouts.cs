using System;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Runtime.Bitmaps;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// The image an asset stands for: its region of the source file, in the palette the asset selects.
    /// Create makes an image the caller owns; Get keeps one per asset, which is replaced after Invalidate.
    /// </summary>
    public static class BitmapCutouts
    {
        static readonly BitmapCutoutCache s_cache = new BitmapCutoutCache(SelectPalette);

        /// <summary>Raised by Invalidate.</summary>
        public static event Action Changed
        {
            add => s_cache.Changed += value;
            remove => s_cache.Changed -= value;
        }

        /// <summary>Marks every cached image outdated, e.g. after a bitmap or a palette changed.</summary>
        public static void Invalidate() => s_cache.Invalidate();

        /// <summary>The cached image of bitmap, or null if its file or region cannot be shown. Owned by the cache.</summary>
        public static Texture2D Get(Bitmap bitmap) => bitmap == null ? null : s_cache.Get(bitmap);

        /// <summary>Creates the image of bitmap, flipped horizontally if mirror is set, or null if its file
        /// or region cannot be shown. The caller releases it with SourceImages.Release.</summary>
        public static Texture2D Create(Bitmap bitmap, bool mirror = false)
            => bitmap == null ? null : s_cache.Create(bitmap, mirror);

        static byte[] SelectPalette(IBitmapRegion region, IndexedImage image)
            => PaletteResolver.ResolvePalette(((Bitmap)region).Palette, image, out _);
    }
}
