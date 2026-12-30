# uWED.Acknex architecture

The editor core (event bus, modes, drawers, service locator, providers) is described in the
[uWED architecture](../../uWED/Docs/Architecture.md). This page covers what the Acknex extension adds.

## Layers

```
Runtime/Model      Assets (Bmap, Ovly, Font, Flic, Model, Sound, Music, Palette) and Templates
                   (Texture, Wall, Thing, Actor, Region, Skill)
Runtime/Registry   TemplateRegistry<T>, asset registries, storage interfaces, name resolvers
Runtime/Script     WDL import: AcknexScriptLoader, ScriptImporter, property maps
Runtime/Bitmaps    palettes, cutouts, texture frames, side source
Runtime/UI         Template editor controls and Manipulator providers
Editor/            UnityEditor-backed storage and asset menu
```

`Runtime/` has no UnityEditor dependency. `Editor/` provides the implementations of the storage and
platform interfaces and is the only place that constructs them.

## Templates

A template is a shared "type" definition referenced by name from map items
(see [Concepts](../../uWED/Docs/Concepts.md#excursion-templates-in-uwedacknex)). Template classes derive from
`TemplateAsset`; their public read/write properties are the editable fields. `TemplateRegistry<T>` owns the
templates of one type, raises `TemplateChanged` and `ListChanged`, and supports `BeginBatch`/`EndBatch`
(flushed as `BatchFlushed`). `ListVersion` increases with every list change so views can skip rebuilding
choice lists.

Editing goes through `TemplateEditSession`: `BeginEdit` creates a working copy, `Apply` writes it back,
`Discard` drops it. Field controls read and write the session's `Current` template. The session logic is
uWED's `EditSession<T>`; `Apply` writes back the tracked properties only.

## Texture data

`TextureTemplate.Bmaps`, `Offset_x` and `Offset_y` are stored side-major: index = `side * Cycles + cycle`.
`Mirror` has one entry per side, `Delay` and `Scycles` one per cycle. `Reshape` keeps entries at their
(side, cycle) position when `Sides` or `Cycles` change. `[PropertyGrid(rows, columns)]` names the
properties that give a list its grid shape; sides are always rows, cycles always columns.

## Bitmap pipeline

Decoding, file lookup and the cutout cache are part of uWED (`uWED.Runtime.Bitmaps`); Acknex adds the palette
handling.

- `AssetFileResolver` locates asset files.
- `SourceImages` / `IndexedImage` decode 8-bit images.
- `AcknexPalettes` selects the palette of a bitmap.
- `BitmapCutouts.Create(bitmap, mirror)` produces one cutout, optionally flipped horizontally.
- `TextureFrames.Create(texture, side)` builds one image per cycle for a side. A texture with `Sky` gets
  one panorama per cycle, all sides stitched left to right.
- `TextureFrameService` caches the frames of the side 0 and raises `TextureFrames.Invalidated`.
- `TextureSideSource` shows one chosen side as an `ITextureSource` (display only). The Template preview uses
  it, so unsaved edits are visible.
- `TextureAnimationClock` ticks every registered animated source.

## Script import

`AcknexScriptLoader` parses a WDL script with WDL2CS (`Assets/ext/WDL2CS`). `ScriptImporter` creates assets
and templates inside a registry batch and writes a result log with timings. Property names are mapped by
`AcknexPropertyMaps` and `AcknexAssetPropertyMaps`.

## UI

- Template window: uWED's `AssetWindow` hosts one `TemplatePane<T>` per template type, created by
  `AcknexTemplateWindowProvider`. Each pane has a list (compact rows) and a `TemplateTabSet` with one tab
  per `TemplatePropertyGroup`.
- `TemplatePropertyPanel` extends uWED's `PropertyPanel`, which builds one field per named property by
  reflection. `TemplateGridField` edits list properties as a grid; `TemplateReferenceField<T>` picks an asset
  or template.
- Manipulators (wall, region, map object, way) reuse the same tabs through `TemplateTabSet`; see [Acknex services](AcknexServices.md).
