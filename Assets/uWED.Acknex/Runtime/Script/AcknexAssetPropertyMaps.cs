using System;
using System.Collections.Generic;
using uWED.Acknex.Runtime.Model.Assets;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// The WDL property tables of the classic asset types. A script declares an asset as
    /// "TYPE name,&lt;file&gt;[,parameters]"; the parser delivers the file as File and the numbers after it
    /// as one Parameters property. Bmap and Ovly take x, y, dx, dy (the region of the file used), Font
    /// takes width and height; the other types have no parameters.
    /// </summary>
    static class AcknexAssetPropertyMaps
    {
        public static readonly PropertyMap<Bmap> Bmap = BuildBitmap<Bmap>();
        public static readonly PropertyMap<Ovly> Ovly = BuildBitmap<Ovly>();
        public static readonly PropertyMap<AssetFont> Font = BuildFont();
        public static readonly PropertyMap<Flic> Flic = BuildFileOnly<Flic>();
        public static readonly PropertyMap<AssetModel> Model = BuildFileOnly<AssetModel>();
        public static readonly PropertyMap<Sound> Sound = BuildFileOnly<Sound>();
        public static readonly PropertyMap<Music> Music = BuildFileOnly<Music>();
        public static readonly PropertyMap<Palette> Palette = BuildPalette();

        static PropertyMap<T> BuildFileOnly<T>() where T : ClassicAsset
        {
            var m = new PropertyMap<T>();
            File(m);
            return m;
        }

        static void File<T>(PropertyMap<T> m) where T : ClassicAsset
        {
            m.Text("File", t => t.File, (t, v) => t.File = v);
        }

        static PropertyMap<T> BuildBitmap<T>() where T : Bitmap
        {
            var m = new PropertyMap<T>();
            File(m);
            m.Custom("Parameters",
                (t, sets, c) =>
                {
                    int[] v = { t.X, t.Y, t.Dx, t.Dy };
                    ApplyNumbers(sets, c, v);
                    t.X = v[0];
                    t.Y = v[1];
                    t.Dx = v[2];
                    t.Dy = v[3];
                },
                t => t.X == 0 && t.Y == 0 && t.Dx == 0 && t.Dy == 0 ? null : Numbers(t.X, t.Y, t.Dx, t.Dy),
                (dst, src) =>
                {
                    dst.X = src.X;
                    dst.Y = src.Y;
                    dst.Dx = src.Dx;
                    dst.Dy = src.Dy;
                });
            return m;
        }

        static PropertyMap<AssetFont> BuildFont()
        {
            var m = new PropertyMap<AssetFont>();
            File(m);
            m.Custom("Parameters",
                (t, sets, c) =>
                {
                    int[] v = { t.Width, t.Height };
                    ApplyNumbers(sets, c, v);
                    t.Width = v[0];
                    t.Height = v[1];
                },
                t => t.Width == 0 && t.Height == 0 ? null : Numbers(t.Width, t.Height),
                (dst, src) =>
                {
                    dst.Width = src.Width;
                    dst.Height = src.Height;
                });
            return m;
        }

        static PropertyMap<Palette> BuildPalette()
        {
            var m = new PropertyMap<Palette>();
            m.Text("Palfile", t => t.Palfile, (t, v) => t.Palfile = v);
            m.Text("Anifile", t => t.Anifile, (t, v) => t.Anifile = v);
            m.Int("Cycle", t => t.Cycle, (t, v) => t.Cycle = v);
            m.Custom("Anicolor", ApplyAnicolor, ReadAnicolor, (dst, src) => dst.Anicolor = new List<PaletteAnimation>(src.Anicolor));
            m.Custom("Range", ApplyRanges, ReadRanges, (dst, src) => dst.Range = new List<PaletteRange>(src.Range));
            m.Flag("Hard", t => t.Hard, (t, v) => t.Hard = v);
            m.Flag("Autorange", t => t.Autorange, (t, v) => t.Autorange = v);
            m.Flag("Blur", t => t.Blur, (t, v) => t.Blur = v);
            return m;
        }

        // Each animated color is four values: color, start, length and delay. Replaces the existing entries.
        static void ApplyAnicolor(Palette palette, List<List<string>> sets, ImportContext c)
        {
            var numbers = new List<int>();
            foreach (var set in sets)
            {
                foreach (var value in set)
                {
                    if (ImportContext.TryParseFloat(value, out float number))
                    {
                        numbers.Add((int)Math.Round(number));
                    }
                    else
                    {
                        c.Warn("Anicolor", $"expected a number, got '{value}'; value ignored");
                        numbers.Add(0);
                    }
                }
            }

            palette.Anicolor.Clear();
            for (int i = 0; i + 3 < numbers.Count; i += 4)
            {
                if (palette.Anicolor.Count >= PaletteAnimation.MaxCount)
                {
                    c.Warn("Anicolor", $"has more than {PaletteAnimation.MaxCount} colors; extra colors ignored");
                    break;
                }
                palette.Anicolor.Add(new PaletteAnimation(numbers[i], numbers[i + 1], numbers[i + 2], numbers[i + 3]));
            }

            if (numbers.Count % 4 != 0)
                c.Warn("Anicolor", "does not consist of groups of four values; the remaining values are ignored");
        }

        static List<List<string>> ReadAnicolor(Palette palette)
        {
            if (palette.Anicolor.Count == 0)
                return null;

            var sets = new List<List<string>>();
            foreach (var entry in palette.Anicolor)
                sets.AddRange(Numbers(entry.Color, entry.Start, entry.Length, entry.Delay));
            return sets;
        }

        // Each range is a pair of values: first color index and color count. Replaces the existing ranges.
        static void ApplyRanges(Palette palette, List<List<string>> sets, ImportContext c)
        {
            var numbers = new List<int>();
            foreach (var set in sets)
            {
                foreach (var value in set)
                {
                    if (ImportContext.TryParseFloat(value, out float number))
                    {
                        numbers.Add((int)Math.Round(number));
                    }
                    else
                    {
                        c.Warn("Range", $"expected a number, got '{value}'; value ignored");
                        numbers.Add(0);
                    }
                }
            }

            palette.Range.Clear();
            for (int i = 0; i + 1 < numbers.Count; i += 2)
                palette.Range.Add(new PaletteRange(numbers[i], numbers[i + 1]));

            if (numbers.Count % 2 != 0)
                c.Warn("Range", "has an odd number of values; the last value is ignored");
        }

        static List<List<string>> ReadRanges(Palette palette)
        {
            if (palette.Range.Count == 0)
                return null;

            var sets = new List<List<string>>();
            foreach (var range in palette.Range)
                sets.AddRange(Numbers(range.Index, range.Count));
            return sets;
        }

        // Fills target by position from every value of every occurrence of the property.
        static void ApplyNumbers(List<List<string>> sets, ImportContext c, int[] target)
        {
            int index = 0;
            foreach (var set in sets)
            {
                foreach (var value in set)
                {
                    if (index >= target.Length)
                    {
                        c.Warn("Parameters", $"has more than {target.Length} values; extra values ignored");
                        return;
                    }
                    if (ImportContext.TryParseFloat(value, out float number))
                        target[index] = (int)Math.Round(number);
                    else
                        c.Warn("Parameters", $"expected a number, got '{value}'; default kept");
                    index++;
                }
            }
        }

        static List<List<string>> Numbers(params int[] values)
        {
            var list = new List<string>(values.Length);
            foreach (int value in values)
                list.Add(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return new List<List<string>> { list };
        }
    }
}
