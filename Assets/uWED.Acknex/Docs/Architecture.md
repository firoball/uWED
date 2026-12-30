[Home](README.md) · [Concepts](Concepts.md) · **Architecture** · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# uWED.Acknex architecture

The extension adds the WDL data of the Acknex engine to uWED: templates, assets, their windows and the script
import. The editor core is described in the [uWED architecture](../../uWED/Docs/Architecture.md).

![The bootstrap connects three UI entry points over shared editing controls to the registries and storage](images/wiring.svg)

Classes marked with * carry "Template" in their name but also serve the classic assets. The frame service
reads from the registries; the synchronizer and the script import write to them.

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

Template and asset classes derive from `TemplateAsset`; their public read/write properties are the editable
fields. `TemplateRegistry<T>` is uWED's `NamedAssetRegistry<T>` for one type. It raises `AssetChanged` and
`ListChanged` and supports `BeginBatch`/`EndBatch` (flushed as `BatchFlushed`). `ListVersion` increases with
every list change so views can skip rebuilding choice lists.

Editing goes through `TemplateEditSession`, which is uWED's `EditSession<T>` for templates and assets; see
[Controls: editing](../../uWED/Docs/ControlsEditing.md).

## Texture data

`TextureTemplate.Bmaps`, `Offset_x` and `Offset_y` are stored side-major: index = `side * Cycles + cycle`.
`Mirror` has one entry per side, `Delay` and `Scycles` one per cycle. `Reshape` keeps entries at their
(side, cycle) position when `Sides` or `Cycles` change. `[PropertyGrid(rows, columns)]` names the
properties that give a list its grid shape; sides are always rows, cycles always columns.

## Bitmaps

File lookup, 8-bit decoding, the cutout cache and animation come from uWED, see
[Bitmaps](../../uWED/Docs/ControlsBitmaps.md) and [Textures](../../uWED/Docs/ControlsTextures.md). Acknex adds:

- `AcknexPalettes` selects the palette a bitmap is drawn with.
- `BitmapCutouts` is uWED's cutout cache using that palette; `Create(bitmap, mirror)` can flip horizontally.
- `TextureFrames.Create(texture, side)` builds one image per cycle for a side. A texture with `Sky` gets
  one panorama per cycle, all sides stitched left to right.
- `TextureFrameService` caches the frames of side 0 and raises `TextureFrames.Invalidated`.
- `TextureSideSource` shows one chosen side as an `ITextureSource` (display only). The Template preview uses
  it, so unsaved edits are visible.

## Script import

`AcknexScriptLoader` parses a WDL script with WDL2CS (`Assets/ext/WDL2CS`). `ScriptImporter` creates assets
and templates inside a registry batch and writes a result log with timings. Property names are mapped by
`AcknexPropertyMaps` and `AcknexAssetPropertyMaps`.

## UI

- Template window: uWED's `AssetWindow` hosts one `TemplatePane<T>` per type, created by
  `AcknexTemplateWindowProvider`. Each pane has a list and a `TemplateTabSet` with one tab per
  `TemplatePropertyGroup`.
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
