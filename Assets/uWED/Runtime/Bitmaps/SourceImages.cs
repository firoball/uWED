using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace uWED.Runtime.Bitmaps
{
    /// <summary>
    /// Reads image files through BmArrayLoader and keeps the decoded images, so that several assets using
    /// one file read it once. An entry is read again when the file's write time changes. Messages of the
    /// loader go to the Unity console.
    /// </summary>
    public static class SourceImages
    {
        sealed class Entry
        {
            public DateTime WriteTime;
            public SourceImage Image;
            public string Reason;
        }

        static readonly Dictionary<string, Entry> s_cache = new Dictionary<string, Entry>();

        /// <summary>Returns the image of file as written by an asset, or null with reason set.</summary>
        public static SourceImage Get(string file, out string reason)
        {
            string path = AssetFileResolver.Resolve(file, out reason);
            if (path == null)
                return null;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (s_cache.TryGetValue(path, out var entry) && entry.WriteTime == writeTime)
            {
                reason = entry.Reason;
                return entry.Image;
            }

            entry = new Entry { WriteTime = writeTime };
            entry.Image = Load(path, out entry.Reason);
            s_cache[path] = entry;
            reason = entry.Reason;
            return entry.Image;
        }

        /// <summary>Drops every cached image.</summary>
        public static void Clear() => s_cache.Clear();

        static SourceImage Load(string path, out string reason)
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

            var palette = new byte[IndexedImage.PaletteSize];
            for (int i = 0; i < 256; i++)
            {
                var color = tileset.Palette[i];
                palette[i * 3] = color[0];
                palette[i * 3 + 1] = color[1];
                palette[i * 3 + 2] = color[2];
            }

            return new IndexedImage(path, master.Width, master.Height, indices, palette);
        }

        /// <summary>Creates a point filtered texture from pixels, rows ordered bottom up.</summary>
        public static Texture2D Build(int width, int height, Color32[] pixels)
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

        /// <summary>Creates a texture showing images from left to right, aligned at the bottom. The images
        /// stay with the caller.</summary>
        public static Texture2D SideBySide(IReadOnlyList<Texture2D> images)
        {
            int width = 0;
            int height = 0;
            foreach (var image in images)
            {
                width += image.width;
                height = Mathf.Max(height, image.height);
            }

            var pixels = new Color32[width * height];
            int x = 0;
            foreach (var image in images)
            {
                var source = image.GetPixels32();
                for (int y = 0; y < image.height; y++)
                    Array.Copy(source, y * image.width, pixels, y * width + x, image.width);

                x += image.width;
            }

            return Build(width, height, pixels);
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
