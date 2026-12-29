# Template editor controls

All classes are in `uWED.Acknex.Runtime.UI.TemplateEditor` unless noted.

| Class | Use |
|---|---|
| `TemplatePropertyGroup` | names the properties of a tab or section; options: `columns`, `clearAllButton`, `placeholders`, `note`, `labels`, `showPreview`, `previewRows`, `showBitmap`, `showPalette`, `plainIntegers` |
| `TemplatePropertyPanel` | builds a field per named property of a template type (reflection); `Bind(session)`, `Refresh()`, `SetStep(step)` |
| `GridField` | list property as a grid, rows and columns from `[TemplateGrid]`; `Bitmap` lists get one foldable section per side with a Mirror toggle; `Refresh()` updates in place, `Rebuild()` recreates cells |
| `TemplateReferenceField<T>` | picker for an asset or template reference; rebuilds its choices only when `TemplateRegistry.ListVersion` changed |
| `BitmapRegionField` / `BitmapRegionView` | bitmap with region selection, grid size, Pow2, font auto size (32x4, 11x1) and the Ovly resolution preview |
| `BitmapThumbnail` | scaled bitmap thumbnail, `SetMirror` flips it |
| `PaletteStrip`, `PaletteGrid`, `PaletteRangeField`, `PaletteSourceField`, `PaletteAnimationField` | palette display and editing |
| `ActorTargetField` | actor target selection |
| `TemplateBrowser`, `TemplateTypePane<T>`, `TemplateWindow` | list and editor hosting |

## Grids

```csharp
[TemplateGrid(nameof(Sides), nameof(Cycles))]   // rows: Sides, columns: Cycles
public List<Bmap> Bmaps { get; set; }

[TemplateGrid(null, nameof(Cycles))]            // a single row of Cycles columns
public List<int> Delay { get; set; }
```

## Texture previews

`ITextureSource` (`uWED.Runtime.UI.Textures`) supplies `DisplayTexture` and raises `DisplayTextureChanged`.
`TextureTemplate` implements it for side 1; `TextureSideSource` shows any other side. Animated sources
register with `TextureAnimationClock`.

## List row icons

`TemplateIndicatorIcons` holds the compact row indicators: callbacks, stacked regions, sides (`◫`), animated
cycles (`▶`). `ListRowHeight` is the fixed row height.
