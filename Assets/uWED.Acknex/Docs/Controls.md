[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **Controls** · [uWED docs](../../uWED/Docs/README.md)

---

# Acknex controls

Controls that need Acknex data, below `uWED.Acknex/Runtime/UI`. The generic controls they build on are in the
[uWED controls reference](../../uWED/Docs/Controls.md). Most are `internal`, so only code in `uWED.Acknex.Runtime` can use them, and `TemplatePropertyPanel` normally creates them for you. None is flagged for UI Builder.

| Control | Folder | Used for | Interface and wiring | Depends on |
|---|---|---|---|---|
| `TemplatePropertyPanel` (public) | `TemplateEditor` | Fields of a Template | `Bind(session)`, `Refresh`, `SetStep`, `IntegerSteppers` | `PropertyPanel`, Template attributes, the field controls below |
| `TemplateTab`, `TemplateTabSet<T>` | `Manipulator` | Template tabs with Clone & Edit | `Bind(template, openName, countByName, step)`, `CloneRequested` | `EditTab`, registry, property panel |
| `TemplateReferenceField<T>` | `TemplateEditor` | Picking another Template or asset | `Value`, `SetValue`, `SetExcluded`, `ValueChanged` | Template registry, `BitmapThumbnail` |
| `BitmapRegionField` | `TemplateEditor` | Bmap, Ovly and Font images | `new(session, refreshHost)`, `Refresh`, `Preview` | `BitmapRegionPanel`, palettes |
| `TemplateGridField` | `TemplateEditor` | Frame and view grids | `new(property, grid, ...)`, `Refresh`, `Rebuild` | `GridField`, thumbnails, Texture Mirror |
| `BitmapThumbnail` | `TemplateEditor` | Small image of a Bitmap in lists | `SetBitmap`, `SetMirror`, `BuildDetailRow` | `Bitmap`, cutouts |
| `ActorTargetField` | `TemplateEditor` | Target of an actor | `SetValue`, `ValueChanged` | `ActorTargetRef`, reference fields |
| `TextureInfoLabel` | `Manipulator` | “name · size · scale” of a texture | `new(texture, prefix, suffix)` | `TextureTemplate` |
| `PaletteStrip`, `PaletteGrid` | `TemplateEditor` | Showing and picking palette colors | Grid: `SetColors`, `SetMarkers`, `Picking`, `Picked` | `Palette`, `SourceImages` |
| `PaletteRangeField`, `PaletteAnimationField` | `TemplateEditor` | Color ranges and animated colors | `Selected`, `SelectionChanged`, `Rebuild`, `ClearSelection` | `Palette`, Template session |
| `PaletteSourceField` | `TemplateEditor` | Which palette an image uses | `SetValue`, `ValueChanged` | Palette registry |

The Template window itself is uWED's `AssetWindow` with one `TemplatePane<T>` per type, see
[Controls: assets](../../uWED/Docs/ControlsAssets.md).

## Sample: edit the region of a Bitmap in an own window

```csharp
using System;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.UI.Editing;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

/// <summary>Edit bar above the region fields of one Bitmap.</summary>
public class BitmapRegionForm : VisualElement
{
    public BitmapRegionForm(BitmapAsset bitmap, Action<TemplateAsset> save)
    {
        var session = new TemplateEditSession(bitmap, save);

        var bar = new SharedEditBar();
        bar.Bind(session, bitmap.Name);
        Add(bar);

        var panel = new TemplatePropertyPanel(typeof(BitmapAsset), new TemplatePropertyGroup("Region", new[] { "X", "Y", "Dx", "Dy" }, columns: 2));
        panel.Bind(session);
        panel.SetEnabled(false);
        Add(panel);

        session.StateChanged += () =>
        {
            panel.SetEnabled(session.IsEditing);
            panel.Refresh();
        };
    }
}
```

## Grids

`[PropertyGrid]` and the grid itself are uWED's, see [Property panel and grids](../../uWED/Docs/ControlsPropertyPanel.md).
`TemplateGridField` adds thumbnails and the mirror flags. The grids of a Texture:

```csharp
[PropertyGrid(nameof(Sides), nameof(Cycles))]   // rows: Sides, columns: Cycles
public List<Bmap> Bmaps { get; set; }

[PropertyGrid(null, nameof(Cycles))]            // a single row of Cycles columns
public List<float> Delay { get; set; }
```

## Texture previews

`TextureTemplate` is an `ITextureSource` (see [Textures](../../uWED/Docs/ControlsTextures.md)) showing side 1.
`TextureSideSource` shows a chosen side, also of an unsaved working copy, and is what the Template preview
uses. Call `Rebuild()` after changing the Texture.

## List row icons

`TemplateIndicatorIcons` holds the compact row indicators: callbacks, stacked regions, sides (`◫`), animated
cycles (`▶`). `ListRowHeight` is the fixed row height.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **Controls** · [uWED docs](../../uWED/Docs/README.md)
