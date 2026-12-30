[Home](README.md) · [Concepts](Concepts.md) · **Architecture** · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# uWED.Acknex architecture

The extension adds the WDL data of the Acknex engine to uWED: templates, assets, their windows and the script
import. The editor core is described in the [uWED architecture](../../uWED/Docs/Architecture.md).

![The bootstrap connects three UI entry points over shared editing controls to the registries and storage](images/wiring.svg)

Classes marked with * serve templates and media assets alike. The frame service reads from the registries;
the synchronizer and the script import write to them.

## Layers

```
Runtime/Model      assets (Bmap, Ovly, Font, Flic, Model, Sound, Music, Palette) and templates
                   (Texture, Wall, Thing, Actor, Region, Way)
Runtime/Registry   template and asset registries, name resolvers, template synchronizer
Runtime/Script     WDL import
Runtime/Bitmaps    palette selection, cutouts, texture frames
Runtime/UI         Manipulators, Template window panes, property controls, providers
Editor/            bootstrap, Inspectors, asset menu, script import dialog
```

Namespaces follow the folders below `Assets/uWED.Acknex`: `Runtime/Registry` is `uWED.Acknex.Runtime.Registry`.
The extension depends on uWED; uWED never references it.

## Startup

`AcknexEditorBootstrap` (`[InitializeOnLoad]`) runs `EditorBootstrap.EnsureInitialized()` of uWED, then creates
the storage, registries, resolvers, synchronizer and providers and registers them with `ServiceLocator`.
When they are registered already, for example after reopening the window, it reloads the registries instead.

## Registries and editing

Every class derives from `AcknexAsset`, and its public read/write properties are the editable fields:

| Base class | Derived types |
|---|---|
| `TemplateAsset` | Texture, Wall, Thing, Actor, Region and Way templates: map items use them by name |
| `FileAsset` | Bmap, Ovly, Font, Flic, Model, Sound, Music: data read from a source file |
| `AcknexAsset` directly | Palette |

Each type has one uWED `NamedAssetRegistry<T>`. It raises `AssetChanged` and `ListChanged` and supports
`BeginBatch`/`EndBatch` (flushed as `BatchFlushed`). `ListVersion` increases with every list change so views can
skip rebuilding choice lists. `MediaRegistries` holds the registries of the media assets (file assets and
Palette), which share one name space.

Editing goes through uWED's `EditSession<AcknexAsset>`; see
[Controls: editing](../../uWED/Docs/ControlsEditing.md).

## Texture data

`TextureTemplate.Bmaps`, `Offset_x` and `Offset_y` are stored side-major: index = `side * Cycles + cycle`.
`Mirror` has one entry per side, `Delay` and `Scycles` one per cycle. `Reshape` keeps entries at their
(side, cycle) position when `Sides` or `Cycles` change. `[PropertyGrid(rows, columns)]` names the
properties that give a list its grid shape; sides are always rows, cycles always columns.

## Bitmaps

File lookup, 8-bit decoding, the cutout cache and animation come from uWED, see
[Bitmaps](../../uWED/Docs/ControlsBitmaps.md) and [Textures](../../uWED/Docs/ControlsTextures.md). Acknex adds:

- `PaletteResolver` selects the palette a bitmap is drawn with.
- `BitmapCutouts` is uWED's cutout cache using that palette; `Create(bitmap, mirror)` can flip horizontally.
- `TextureFrames.Create(texture, side)` builds one image per cycle for a side. A texture with `Sky` gets
  one panorama per cycle, all sides stitched left to right.
- `TextureFrameService` caches the frames of side 0 and raises `TextureFrames.Invalidated`.
- `TextureSideSource` shows one chosen side as an `ITextureSource` (display only). The Template preview uses
  it, so unsaved edits are visible.

## Region floors and ceilings

`AcknexRegionSurfaceProvider` supplies uWED's
[region surfaces](../../uWED/Docs/Architecture.md#region-surfaces) from the `RegionTemplate` of a Region:

| Value | Source |
|---|---|
| image | `Floor_tex` or `Ceil_tex` |
| rotation | `Floor_angle` or `Ceil_angle`, in radians |
| rotation center | the first placed object of the `Genius` template, else the map origin |
| offset | `Floor_offs_x/y` or `Ceil_offs_x/y` |
| scale | `Scale_x/y` of the texture template |
| brightness | 1 + region `Ambient` + texture `Ambient` |

For a map point (x, y), center (gx, gy) and angle a:

```
dx = x - gx                          dy = y - gy
px =  dx cos a + dy sin a + gx       py = -dx sin a + dy cos a + gy
U  = -(Scale_x px + offs_x)          V  =  Scale_y py + offs_y
```

U and V are texels, V counted from the top of the image. Map units are map view units divided by 8, the
default scale of `MapWmpLoader`. The global ambient of a script is not applied.

The provider raises `SurfacesChanged` when the Region, Texture, Thing or Actor registry changes.

## Script import

`AcknexScriptLoader` parses a WDL script with WDL2CS (`Assets/ext/WDL2CS`). `ScriptImporter` creates assets
and templates inside a registry batch and writes a result log with timings. Property names are mapped by
`AcknexPropertyMaps` and `AcknexAssetPropertyMaps`.

## UI

- Template window: uWED's `AssetWindow` hosts one `AcknexPane<T>` per type, created by
  `AcknexAssetWindowProvider`. Each pane has a list and a `AcknexTabSet` with one tab per
  `AcknexPropertyGroup`.
- [Manipulators](Manipulators.md) reuse the same tabs.
- [Inspectors](Inspectors.md) show the same property groups one below the other.

## Platform split

`Runtime/` has no `UnityEditor` dependency, and the storage it uses is uWED's `IAssetStorageService`. The
Acknex bootstrap exists for the Editor only: a standalone host has to provide its own registration, including
`IAssetStorageService`, and set `TextureAnimationClock.PumpStarter`, or animated previews stay on their first
frame. See also [uWED platform split](../../uWED/Docs/Architecture.md#platform-split).

## Rules

The [uWED rules](../../uWED/Docs/Architecture.md#rules) apply. In addition, elements are built once in the
constructor and updated through `Bind()` / `Refresh()`; target Unity 6.3 LTS (C# 9, block-scoped namespaces).

---

[Home](README.md) · [Concepts](Concepts.md) · **Architecture** · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
