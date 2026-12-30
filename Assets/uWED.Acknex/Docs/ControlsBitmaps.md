[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · [Template editing](ControlsTemplateEditing.md) · **Bitmaps and textures** · [Palettes](ControlsPalettes.md)

---

# Bitmaps and textures

![A bitmap cuts a region out of a source image; a texture combines bitmaps into sides and cycles](images/control-acknexbitmaps.svg)

A `Bmap` or `Ovly` is a region of a source file; a `TextureTemplate` arranges bitmaps in sides and cycles.
Loading, decoding and animation come from uWED, see [Bitmaps](../../uWED/Docs/ControlsBitmaps.md) and
[Textures](../../uWED/Docs/ControlsTextures.md).

**Why not load the image yourself:** these controls resolve the file below the script folder, apply the palette
the bitmap selects, share cached cutouts and update when a bitmap or palette changes.

| Control | Use it for | Interface |
|---|---|---|
| `BitmapRegionField` (internal) | Image of a bitmap with its region; dragging while editing. For a font the cell grid | `Refresh`, `Preview`; created by the panel with `showBitmap` |
| `BitmapThumbnail` (internal) | Square image in lists and grids | `SetBitmap`, `SetMirror`, `BuildDetailRow` |
| `TextureSideSource` | One side of a texture, also of an unsaved working copy | `Bind(texture, side)`, `Rebuild`, `Unbind` |
| `TextureInfoLabel` | “name · size · scale” of a texture | `new(texture, prefix, suffix)` |
| `TextureReferenceDetailView` | Thumbnail, info line, picker row, texture slot | `BuildThumbnail`, `BuildCompactInfoLabel`, `BuildDetailRow`, `ShowInSlot` |
| `TemplateIndicatorIcons` | Icon for templates with callbacks, row height of lists | `BuildActionIcon`, `ListRowHeight`, `FitToListRow` |

## Sample: preview a chosen side of a texture

`TextureTemplate` is an `ITextureSource` itself and shows side 1. Use `TextureSideSource` for another side and
unbind it when the view goes away.

```csharp
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;

/// <summary>Animated preview of one side with the texture's name and size below.</summary>
public class SidePreview : VisualElement
{
    readonly TextureSideSource m_source = new TextureSideSource();

    public SidePreview(TextureTemplate texture, int side)
    {
        var view = new TextureSourceView(96);
        Add(view);
        Add(TextureReferenceDetailView.BuildCompactInfoLabel(texture));

        RegisterCallback<AttachToPanelEvent>(_ =>
        {
            m_source.Bind(texture, side);   // side is zero-based
            view.Show(m_source);
        });
        RegisterCallback<DetachFromPanelEvent>(_ => m_source.Unbind());
    }
}
```

## Sample: edit the region of a bitmap

```csharp
using System;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Editing;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

/// <summary>Edit bar above the region fields of one bitmap.</summary>
public class BitmapRegionForm : VisualElement
{
    public BitmapRegionForm(BitmapAsset bitmap, Action<AcknexAsset> save)
    {
        var session = new EditSession<AcknexAsset>(bitmap, save);

        var bar = new SharedEditBar();
        bar.Bind(session, bitmap.Name);
        Add(bar);

        var panel = new AcknexPropertyPanel(typeof(BitmapAsset),
            new AcknexPropertyGroup("Region", new[] { "X", "Y", "Dx", "Dy" }, columns: 2, showBitmap: true, plainIntegers: true));
        panel.Bind(session);
        Add(panel);
    }
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · [Template editing](ControlsTemplateEditing.md) · **Bitmaps and textures** · [Palettes](ControlsPalettes.md)
