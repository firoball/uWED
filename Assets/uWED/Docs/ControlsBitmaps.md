[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · **Bitmaps** · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)

---

# Bitmaps and region editing

![The region panel with toolbar, image and marked rectangle](images/control-bitmapregion.svg)

**Use `BitmapRegionPanel`** when an asset is defined by a part of an image file: a sprite, one frame of an
animation, the cells of a font. Use `BitmapRegionView` if you bring your own toolbar or need none.

**Why not an `Image` element with own drag code:** the view works in image pixels at every zoom level, lets
the user create, move and resize the region, and can show a grid and snap sizes to powers of two. The panel
remembers these settings.

## The classes behind it

| Need | Class | What you would otherwise handle |
|---|---|---|
| find a file named in a script or asset | `AssetFileResolver` | relative paths, sub folders, wrong upper or lower case |
| read an 8-bit image | `SourceImages` | the 8-bit formats (Unity does not import them), caching, reload after a file change |
| get one rectangle as a texture | `BitmapCutoutCache` | clamping to the image, palette, point filtering, mirroring, reuse |

Describe the rectangle by implementing `IBitmapRegion`; the classes and your own asset then share one definition.

**Ownership.** Textures you create (`CreateTexture`, `BitmapCutoutCache.Create`) are yours and must be freed
with `SourceImages.Release`. Textures from `BitmapCutoutCache.Get` belong to the cache.

## Interfaces

| Type | Interface | Wiring |
|---|---|---|
| `BitmapRegionPanel` | `View`, `ReloadRequested`, `PrefsKey`, `ShowRegion`, `AddToolbarItem` | Toolbar and view. Set image and region on `View`. Give each use its own `PrefsKey`. |
| `BitmapRegionView` | `SetTexture`, `SetRegion`, `SetEditable`, `SetRegionVisible`, `SetCellGrid`, `Fit`, `FitRegion`, `SetZoom`, `GridSize`, `SnapPow2`, `RegionChanged`, `RegionPreview`, `ZoomChanged` | Read-only until `SetEditable(true)`. `RegionChanged` fires once per drag; `RegionPreview` during it. |
| `IndexedImage` | `Width`, `Height`, `Palette`, `Bounds`, `CreateTexture(region[, palette])` | The 8-bit image `SourceImages.Get` returns, a `SourceImage`. |
| `IBitmapRegion` | `File`, `X`, `Y`, `Dx`, `Dy` | Implement it on your asset. A size of 0 or less reaches to the image edge. |
| `SourceImages` | `Get(file, out reason)`, `SideBySide`, `Release`, `Clear` | Reads 8-bit images. Release every texture you create. |
| `BitmapCutoutCache` | `Get(region)`, `Create(region, mirror)`, `Invalidate`, `Changed` | `Get` returns a texture the cache owns. `Create` returns one you release. |
| `AssetFileResolver` | `RootFolder`, `Resolve(file, out reason)`, `Invalidate` | Looks for files below `RootFolder`, ignoring case. |

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.UI.Textures;

/// <summary>A sprite defined as a rectangle of an image file.</summary>
public class SpriteRegion : IBitmapRegion
{
    public string File { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Dx { get; set; }
    public int Dy { get; set; }
}

/// <summary>Edits the rectangle of a SpriteRegion and shows the cutout.</summary>
public class SpriteRegionEditor : VisualElement
{
    readonly SpriteRegion m_sprite;
    readonly BitmapRegionPanel m_panel = new BitmapRegionPanel { PrefsKey = "MyGame::SpriteRegionEditor" };
    readonly BitmapCutoutCache m_cutouts = new BitmapCutoutCache();
    readonly TextureSourceView m_cutout = new TextureSourceView(96f);
    Texture2D m_sheetTexture;

    public SpriteRegionEditor(SpriteRegion sprite)
    {
        m_sprite = sprite;
        m_panel.ReloadRequested += Reload;
        m_panel.View.RegionChanged += region =>
        {
            m_sprite.X = region.x;
            m_sprite.Y = region.y;
            m_sprite.Dx = region.width;
            m_sprite.Dy = region.height;
            m_cutouts.Invalidate();
            m_cutout.SetImage(m_cutouts.Get(m_sprite));
        };
        Add(m_panel);
        Add(m_cutout);

        RegisterCallback<AttachToPanelEvent>(_ => Load());
        RegisterCallback<DetachFromPanelEvent>(_ => Release());
    }

    void Load()
    {
        Release();
        var sheet = SourceImages.Get(m_sprite.File, out var reason);
        if (sheet == null)
        {
            Debug.LogWarning(reason);
            return;
        }

        m_sheetTexture = sheet.CreateTexture(sheet.Bounds);
        m_panel.View.SetTexture(m_sheetTexture);
        m_panel.View.SetRegion(m_sprite.X, m_sprite.Y, m_sprite.Dx, m_sprite.Dy);
        m_panel.View.SetEditable(true);
        m_cutout.SetImage(m_cutouts.Get(m_sprite));
    }

    void Reload()
    {
        AssetFileResolver.Invalidate();
        SourceImages.Clear();
        m_cutouts.Invalidate();
        Load();
    }

    void Release()
    {
        if (m_sheetTexture == null)
            return;

        m_panel.View.SetTexture(null);
        SourceImages.Release(m_sheetTexture);
        m_sheetTexture = null;
    }
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · **Bitmaps** · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)
