using System;
using System.Collections.Generic;
using UnityEngine;

namespace uWED.Runtime.Bitmaps
{
    /// <summary>
    /// The images of bitmap regions. Create makes an image the caller owns; Get keeps one per region
    /// object, which is replaced after Invalidate.
    /// </summary>
    public sealed class BitmapCutoutCache
    {
        sealed class Entry
        {
            public int Version;
            public Texture2D Texture;
        }

        readonly Dictionary<IBitmapRegion, Entry> m_cache = new Dictionary<IBitmapRegion, Entry>();
        readonly Func<IBitmapRegion, BitmapSheet, byte[]> m_palette;
        int m_version;

        /// <summary>Raised by Invalidate.</summary>
        public event Action Changed;

        /// <summary>palette selects the colors of a region; without it the palette of the file is used.</summary>
        public BitmapCutoutCache(Func<IBitmapRegion, BitmapSheet, byte[]> palette = null)
        {
            m_palette = palette;
        }

        /// <summary>Marks every cached image outdated.</summary>
        public void Invalidate()
        {
            m_version++;
            Changed?.Invoke();
        }

        /// <summary>The cached image of source, or null if its file or region cannot be shown. Owned by the
        /// cache.</summary>
        public Texture2D Get(IBitmapRegion source)
        {
            if (source == null)
                return null;

            if (m_cache.TryGetValue(source, out var entry) && entry.Version == m_version)
                return entry.Texture;

            if (entry == null)
            {
                entry = new Entry();
                m_cache[source] = entry;
            }

            BitmapSheets.Release(entry.Texture);
            entry.Texture = Create(source);
            entry.Version = m_version;
            return entry.Texture;
        }

        /// <summary>Creates the image of source, flipped horizontally if mirror is set, or null if its file
        /// or region cannot be shown. The caller releases it with BitmapSheets.Release.</summary>
        public Texture2D Create(IBitmapRegion source, bool mirror = false)
        {
            if (source == null)
                return null;

            var sheet = BitmapSheets.Get(source.File, out _);
            if (sheet == null)
                return null;

            int x = Mathf.Clamp(source.X, 0, sheet.Width - 1);
            int y = Mathf.Clamp(source.Y, 0, sheet.Height - 1);
            int width = source.Dx > 0 ? source.Dx : sheet.Width - x;
            int height = source.Dy > 0 ? source.Dy : sheet.Height - y;
            var region = new RectInt(x, y, Mathf.Min(width, sheet.Width - x), Mathf.Min(height, sheet.Height - y));

            var palette = m_palette?.Invoke(source, sheet) ?? sheet.Palette;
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
