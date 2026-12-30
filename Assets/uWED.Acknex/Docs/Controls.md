[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: **Overview** · [Template editing](ControlsTemplateEditing.md) · [Bitmaps and textures](ControlsBitmaps.md) · [Palettes](ControlsPalettes.md)

---

# Acknex controls

Controls that need Acknex data, below `uWED.Acknex/Runtime/UI`. The generic controls they build on are in the
[uWED controls reference](../../uWED/Docs/Controls.md); look there first if your data is not an Acknex asset.

## Which control when

| I want to… | Use | Page |
|---|---|---|
| show and edit the properties of a template or asset | `AcknexPropertyPanel` | [Template editing](ControlsTemplateEditing.md) |
| group those properties and add a preview | `AcknexPropertyGroup` | [Template editing](ControlsTemplateEditing.md) |
| add template tabs to a window | `AcknexTab`, `AcknexTabSet<T>` | [Template editing](ControlsTemplateEditing.md) |
| let a property refer to a template or asset | `AcknexReferenceField<T>` | [Template editing](ControlsTemplateEditing.md) |
| choose what an actor moves to or follows | `ActorTargetField` | [Template editing](ControlsTemplateEditing.md) |
| edit frames per side and cycle | `TemplateGridField` | [Template editing](ControlsTemplateEditing.md) |
| mark the cutout of a Bmap or the grid of a font | `BitmapRegionField` | [Bitmaps and textures](ControlsBitmaps.md) |
| show a small image of a Bmap in a list | `BitmapThumbnail` | [Bitmaps and textures](ControlsBitmaps.md) |
| preview one side of a texture | `TextureSideSource` | [Bitmaps and textures](ControlsBitmaps.md) |
| describe a texture in one line or a list row | `TextureInfoLabel`, `TextureReferenceDetailView` | [Bitmaps and textures](ControlsBitmaps.md) |
| choose which palette an image uses | `PaletteSourceField` | [Palettes](ControlsPalettes.md) |
| edit ranges and animated colors of a palette | `PaletteStrip`, `PaletteRangeField`, `PaletteAnimationField` | [Palettes](ControlsPalettes.md) |

## Why not own code

- **Fields follow the properties.** A property named in a layout appears in the Manipulator tabs, the Template
  window and the Inspector.
- **Shared data stays consistent.** A template is used by many map items. The edit session keeps changes in a
  working copy until Apply, and open views reload afterwards.
- **Images follow their sources.** Previews resolve the palette and file of a bitmap, animate textures and
  rebuild when a bitmap or palette changes.

Write a control of your own for data that has no property behind it, or a layout none of these can express.

## All controls

**Public** controls can be used from your own assembly. The others are `internal` to `uWED.Acknex.Runtime`;
`AcknexPropertyPanel` creates most of them for you. None is flagged for UI Builder.

| Control | Folder | Public | Depends on |
|---|---|---|---|
| `AcknexPropertyPanel`, `AcknexPropertyGroup` | `TemplateEditor` | yes | `PropertyPanel`, `PropertyGroup` |
| `AcknexTab` | `Manipulator` | yes | `EditTab`, property panel |
| `AcknexTabSet<T>` | `Manipulator` | no | `EditTabSet`, registry, resolver |
| `AcknexReferenceField<T>` | `TemplateEditor` | no | `AssetReferenceField<T>` |
| `ActorTargetField` | `TemplateEditor` | no | `ActorTargetRef`, reference fields |
| `TemplateGridField` | `TemplateEditor` | no | `GridField`, thumbnails |
| `BitmapRegionField`, `BitmapThumbnail` | `TemplateEditor` | no | `BitmapRegionPanel`, cutouts, palettes |
| `TextureInfoLabel`, `TextureReferenceDetailView` | `Manipulator` | yes | `TextureTemplate` |
| `TemplateIndicatorIcons` | `Manipulator` | yes | `MapObjectTemplate` |
| `PaletteSourceField`, `PaletteStrip`, `PaletteGrid` | `TemplateEditor` | no | Palette registry |
| `PaletteRangeField`, `PaletteAnimationField` | `TemplateEditor` | no | edit session |

The Template window itself is uWED's `AssetWindow` with one `AcknexPane<T>` per type, see
[uWED assets](../../uWED/Docs/ControlsAssets.md).

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: **Overview** · [Template editing](ControlsTemplateEditing.md) · [Bitmaps and textures](ControlsBitmaps.md) · [Palettes](ControlsPalettes.md)
