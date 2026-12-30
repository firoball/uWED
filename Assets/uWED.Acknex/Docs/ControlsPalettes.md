[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · [Template editing](ControlsTemplateEditing.md) · [Bitmaps and textures](ControlsBitmaps.md) · **Palettes**

---

# Palettes

![The palette source of a bitmap selects the active palette, the file's own palette or a named Palette](images/control-acknexpalettes.svg)

Acknex bitmaps are 8 bit. Which colors they are drawn with is set by their `Palette` property: empty for the
active `Palette` asset, `BitmapPaletteSource.Own` for the palette of the file, otherwise the name of a
`Palette`.

**Use** `[PaletteSource]` on a string property to get the matching picker, and `showPalette` on an
`AcknexPropertyGroup` to show the colors of a `Palette`. **Why not a text field:** the picker follows the
Palette registry, and ranges and animated colors can be marked in the color grid.

```csharp
[PaletteSource]
public string Palette { get => m_palette; set => m_palette = value ?? string.Empty; }
```

| Control (internal) | Use | Interface |
|---|---|---|
| `PaletteSourceField` | Picker for a `[PaletteSource]` property | `SetValue`, `ValueChanged` |
| `PaletteStrip` | Colors of a palette file with ranges outlined; picks ranges and animated colors | `SetSelectedRange`, `SetSelectedColor`, `Refresh` |
| `PaletteGrid` | 16 × 16 color grid | `SetColors`, `SetMarkers`, `Picking`, `Picked` |
| `PaletteRangeField` | Rows of the `Range` list | `SelectionChanged`, `Rebuild`, `ClearSelection` |
| `PaletteAnimationField` | Rows of the `Anicolor` list | `SelectionChanged`, `Rebuild`, `ClearSelection` |

`PaletteResolver` (public, `uWED.Acknex.Runtime.Bitmaps`) does the same resolution in code:

| Member | Purpose |
|---|---|
| `ResolvePalette(source, image, out note)` | 768 bytes of RGB; falls back to the palette of the file and says why in `note` |
| `CreatePaletteTexture(palette)` | 16 × 16 texture of the colors; release it with `SourceImages.Release` |

## Sample: show the palette a bitmap is drawn with

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Runtime.Bitmaps;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

/// <summary>Color swatch of a bitmap's palette.</summary>
public class PaletteSwatch : VisualElement
{
    public PaletteSwatch(BitmapAsset bitmap)
    {
        var image = SourceImages.Get(bitmap.File, out var reason) as IndexedImage;
        if (image == null)
        {
            Add(new Label(reason ?? "image has no palette"));
            return;
        }

        var colors = PaletteResolver.ResolvePalette(bitmap.Palette, image, out var note);
        var texture = PaletteResolver.CreatePaletteTexture(colors);
        texture.filterMode = FilterMode.Point;

        Add(new Image { image = texture, style = { width = 128, height = 128 } });
        if (note != null)
            Add(new Label(note));

        RegisterCallback<DetachFromPanelEvent>(_ => SourceImages.Release(texture));
    }
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · [Template editing](ControlsTemplateEditing.md) · [Bitmaps and textures](ControlsBitmaps.md) · **Palettes**
