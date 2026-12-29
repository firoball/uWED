using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Reads image files through BmArrayLoader and keeps the decoded images, so that several assets using
    /// one file read it once. An entry is read again when the file's write time changes. Messages of the
    /// loader go to the Unity console.
    /// </summary>
    public static class BitmapSheets
    {
        sealed class Entry
        {
            public DateTime WriteTime;
            public BitmapSheet Sheet;
            public string Reason;
        }

        static readonly Dictionary<string, Entry> s_cache = new Dictionary<string, Entry>();

        /// <summary>Returns the image of file as written by an asset, or null with reason set.</summary>
        public static BitmapSheet Get(string file, out string reason)
        {
            string path = AssetFileResolver.Resolve(file, out reason);
            if (path == null)
                return null;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (s_cache.TryGetValue(path, out var entry) && entry.WriteTime == writeTime)
            {
                reason = entry.Reason;
                return entry.Sheet;
            }

            entry = new Entry { WriteTime = writeTime };
            entry.Sheet = Load(path, out entry.Reason);
            s_cache[path] = entry;
            reason = entry.Reason;
            return entry.Sheet;
        }

        /// <summary>Drops every cached image.</summary>
        public static void Clear() => s_cache.Clear();

        static BitmapSheet Load(string path, out string reason)
        {
            reason = null;
            string label = Path.GetFileName(path);
            var loader = global::BmArrayLoader.BmArrayLoader.GetLoader(path);
            if (loader == null)
            {
                reason = $"{label}: unsupported file type";
                Debug.LogWarning($"Bitmap {reason}");
                return null;
            }

            global::BmArrayLoader.Tileset tileset = null;
            bool loaded;
            var capture = new LineCapture();
            var previous = Console.Out;
            try
            {
                Console.SetOut(capture);
                loaded = loader.Load(path, out tileset);
            }
            catch (Exception e)
            {
                loaded = false;
                capture.WriteLine("ERROR: " + e.Message);
            }
            finally
            {
                Console.SetOut(previous);
            }

            capture.Report(label);
            if (!loaded || tileset == null || tileset.Master == null)
            {
                reason = $"{label}: could not be loaded";
                return null;
            }

            var master = tileset.Master;
            var indices = new byte[master.Size];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = master[i];

            var palette = new byte[BitmapSheet.PaletteSize];
            for (int i = 0; i < 256; i++)
            {
                var color = tileset.Palette[i];
                palette[i * 3] = color[0];
                palette[i * 3 + 1] = color[1];
                palette[i * 3 + 2] = color[2];
            }

            return new BitmapSheet(path, master.Width, master.Height, indices, palette);
        }

        /// <summary>Creates a texture of sheet using palette (BitmapSheet.PaletteSize bytes). Colors are opaque,
        /// the texture is point filtered.</summary>
        public static Texture2D CreateTexture(BitmapSheet sheet, byte[] palette)
            => CreateTexture(sheet, palette, new RectInt(0, 0, sheet.Width, sheet.Height));

        /// <summary>Creates a texture of the part of sheet inside region, which must lie inside the image.</summary>
        public static Texture2D CreateTexture(BitmapSheet sheet, byte[] palette, RectInt region)
        {
            var pixels = new Color32[region.width * region.height];
            for (int y = 0; y < region.height; y++)
            {
                int row = (region.height - 1 - y) * region.width;
                int source = (region.y + y) * sheet.Width + region.x;
                for (int x = 0; x < region.width; x++)
                {
                    int index = sheet.Indices[source + x] * 3;
                    pixels[row + x] = new Color32(palette[index], palette[index + 1], palette[index + 2], 255);
                }
            }

            return Build(region.width, region.height, pixels);
        }

        /// <summary>Creates a 16 by 16 texture showing the 256 colors of palette, index 0 at the top left.</summary>
        public static Texture2D CreatePaletteTexture(byte[] palette)
        {
            var pixels = new Color32[256];
            for (int i = 0; i < 256; i++)
            {
                int row = (15 - i / 16) * 16 + i % 16;
                pixels[row] = new Color32(palette[i * 3], palette[i * 3 + 1], palette[i * 3 + 2], 255);
            }

            return Build(16, 16, pixels);
        }

        internal static Texture2D Build(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>Destroys a texture created by this class.</summary>
        public static void Release(Texture2D texture)
        {
            if (texture == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(texture);
            else
                UnityEngine.Object.DestroyImmediate(texture);
        }

        /// <summary>Returns the palette bitmap should be drawn with, according to its Palette property. If the
        /// wanted palette is not available the palette of sheet is returned and note tells why.</summary>
        public static byte[] ResolvePalette(string source, BitmapSheet sheet, out string note)
        {
            note = null;
            if (source == BitmapPaletteSource.Own)
                return sheet.Palette;

            if (!ServiceLocator.TryGet<AcknexAssetRegistries>(out var registries))
            {
                note = "no palettes available";
                return sheet.Palette;
            }

            Palette palette = null;
            if (string.IsNullOrEmpty(source))
            {
                foreach (var candidate in registries.Palettes.Choices)
                {
                    if (candidate != null && candidate.Active)
                    {
                        palette = candidate;
                        break;
                    }
                }
                if (palette == null)
                {
                    note = "no active palette; using the palette of the file";
                    return sheet.Palette;
                }
            }
            else
            {
                palette = registries.Palettes.Get(source);
                if (palette == null)
                {
                    note = $"palette '{source}' not found; using the palette of the file";
                    return sheet.Palette;
                }
            }

            var paletteSheet = Get(palette.Palfile, out var reason);
            if (paletteSheet == null)
            {
                note = $"palette '{palette.Name}': {reason}; using the palette of the file";
                return sheet.Palette;
            }

            return paletteSheet.Palette;
        }

        /// <summary>TextWriter collecting the lines BmArrayLoader writes to the console.</summary>
        sealed class LineCapture : StringWriter
        {
            public LineCapture() : base(new StringBuilder()) { }

            /// <summary>Writes the collected lines to the Unity console, lines marked ERROR as errors.</summary>
            public void Report(string label)
            {
                Flush();
                foreach (var line in ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string text = $"Bitmap {label}: {line.Trim()}";
                    if (line.Contains("ERROR") || line.Contains("error"))
                        Debug.LogError(text);
                    else
                        Debug.Log(text);
                }
            }
        }
    }
}
