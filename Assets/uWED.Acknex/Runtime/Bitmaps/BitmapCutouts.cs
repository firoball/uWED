using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// The image an asset stands for: its region of the source file, in the palette the asset selects.
    /// Create makes an image the caller owns; Get keeps one per asset, which is replaced after Invalidate.
    /// </summary>
    public static class BitmapCutouts
    {
        sealed class Entry
        {
            public int Version;
            public Texture2D Texture;
        }

        static readonly Dictionary<Bitmap, Entry> s_cache = new Dictionary<Bitmap, Entry>();
        static int s_version;

        /// <summary>Raised by Invalidate.</summary>
        public static event Action Changed;

        /// <summary>Marks every cached image outdated, e.g. after a bitmap or a palette changed.</summary>
        public static void Invalidate()
        {
            s_version++;
            Changed?.Invoke();
        }

        /// <summary>The cached image of bitmap, or null if its file or region cannot be shown. Owned by the cache.</summary>
        public static Texture2D Get(Bitmap bitmap)
        {
            if (bitmap == null)
                return null;

            if (s_cache.TryGetValue(bitmap, out var entry) && entry.Version == s_version)
                return entry.Texture;

            if (entry == null)
            {
                entry = new Entry();
                s_cache[bitmap] = entry;
            }

            BitmapSheets.Release(entry.Texture);
            entry.Texture = Create(bitmap);
            entry.Version = s_version;
            return entry.Texture;
        }

        /// <summary>Creates the image of bitmap, flipped horizontally if mirror is set, or null if its file
        /// or region cannot be shown. The caller releases it with BitmapSheets.Release.</summary>
        public static Texture2D Create(Bitmap bitmap, bool mirror = false)
        {
            if (bitmap == null)
                return null;

            var sheet = BitmapSheets.Get(bitmap.File, out _);
            if (sheet == null)
                return null;

            int x = Mathf.Clamp(bitmap.X, 0, sheet.Width - 1);
            int y = Mathf.Clamp(bitmap.Y, 0, sheet.Height - 1);
            int width = bitmap.Dx > 0 ? bitmap.Dx : sheet.Width - x;
            int height = bitmap.Dy > 0 ? bitmap.Dy : sheet.Height - y;
            var region = new RectInt(x, y, Mathf.Min(width, sheet.Width - x), Mathf.Min(height, sheet.Height - y));

            var palette = BitmapSheets.ResolvePalette(bitmap.Palette, sheet, out _);
            var texture = BitmapSheets.CreateTexture(sheet, palette, region);
            if (mirror)
                FlipHorizontally(texture);
            return texture;
        }

        static void FlipHorizontally(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            int width = texture.width;
            for (int y = 0; y < texture.height; y++)
                Array.Reverse(pixels, y * width, width);

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }
    }
}
