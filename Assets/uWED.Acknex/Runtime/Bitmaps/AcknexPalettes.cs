using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>Selects and displays the palettes of Acknex assets.</summary>
    public static class AcknexPalettes
    {
        /// <summary>Returns the palette bitmap should be drawn with, according to its Palette property. If the
        /// wanted palette is not available the palette of image is returned and note tells why.</summary>
        public static byte[] ResolvePalette(string source, IndexedImage image, out string note)
        {
            note = null;
            if (source == BitmapPaletteSource.Own)
                return image.Palette;

            if (!ServiceLocator.TryGet<AcknexAssetRegistries>(out var registries))
            {
                note = "no palettes available";
                return image.Palette;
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
                    return image.Palette;
                }
            }
            else
            {
                palette = registries.Palettes.Get(source);
                if (palette == null)
                {
                    note = $"palette '{source}' not found; using the palette of the file";
                    return image.Palette;
                }
            }

            var paletteImage = SourceImages.Get(palette.Palfile, out var reason) as IndexedImage;
            if (paletteImage == null)
            {
                note = $"palette '{palette.Name}': {reason ?? "image has no palette"}; using the palette of the file";
                return image.Palette;
            }

            return paletteImage.Palette;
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

            return SourceImages.Build(16, 16, pixels);
        }
    }
}
