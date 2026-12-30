[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **Controls**\
Controls: **Overview** · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)

---

# uWED controls

Reusable UI controls and the classes behind them. Controls that need Acknex data are listed in
[`uWED.Acknex/Docs`](../../uWED.Acknex/Docs/TemplateEditorControls.md).

## Which control when

| I want to… | Use | Page |
|---|---|---|
| let the user change a number (height, speed, count) | `NumberStepperField` | [Values and dialogs](ControlsValuesAndDialogs.md) |
| change two numbers that belong together (offset, size) | `Vector2StepperField` | [Values and dialogs](ControlsValuesAndDialogs.md) |
| set a direction | `AngleDial` | [Values and dialogs](ControlsValuesAndDialogs.md) |
| let the user pick or type a name | `ComboBoxField` | [Values and dialogs](ControlsValuesAndDialogs.md) |
| ask before something is lost or overwritten | `ConfirmOverlay` | [Values and dialogs](ControlsValuesAndDialogs.md) |
| show an image, still or animated | `TextureSourceView` | [Textures](ControlsTextures.md) |
| show an image with its name and data | `TextureCard` | [Textures](ControlsTextures.md) |
| show a surface texture together with its offset | `NameTextureSlot` | [Textures](ControlsTextures.md) |
| let the user mark a rectangle in an image file | `BitmapRegionPanel` | [Bitmaps](ControlsBitmaps.md) |
| change something that many map items share | `EditSession<T>`, `SharedEditBar`, `EditTab` | [Shared editing](ControlsEditing.md) |
| edit many properties of an asset without building each field | `PropertyPanel` | [Property panel](ControlsPropertyPanel.md) |
| edit a table of values | `GridField` | [Property panel](ControlsPropertyPanel.md) |
| let a property refer to another asset | `AssetReferenceField<T>` | [Assets](ControlsAssets.md) |
| list, create, rename and delete assets | `AssetWindow` | [Assets](ControlsAssets.md) |

## Item value or shared value

This decides which family of controls fits.

- **The value belongs to one map item** (the Z of this object, the offset of this segment): put a value field
  into the Manipulator and write it in `WriteBack`. The window's OK and Cancel handle it.
- **The value belongs to something many items refer to** (the image of all torches): store it in a
  `NamedAsset` and edit it through an edit session. The window's OK and Cancel do not apply it; the bar's
  Apply and Discard do.

The [tutorial](Tutorial.md) builds a Manipulator that does both.

## All controls

Paths are below `Assets/`. **UI Builder** = flagged `[UxmlElement]`.

| Control | Location | Used for, for example | UI Builder | Sample |
|---|---|---|---|---|
| `NumberStepperField` | `uWED/Runtime/UI/Manipulator` | Vertex Z, object angle, Template numbers | yes | [1](ControlsValuesAndDialogs.md) |
| `Vector2StepperField` | `uWED/Runtime/UI/Manipulator` | Segment offset, region floor and ceiling height | yes | [1](ControlsValuesAndDialogs.md) |
| `AngleDial` | `uWED/Runtime/UI/Manipulator` | Facing direction of a map object | yes | [1](ControlsValuesAndDialogs.md) |
| `ComboBoxField`, `GenericComboBoxField<T>` | `ext/GenericComboBoxField` | Object name, Template picker | `ComboBoxField` only | [1](ControlsValuesAndDialogs.md) |
| `ConfirmOverlay` | `uWED/Runtime/UI/Manipulator` | “Discard changes?” in the Template window | yes | [1](ControlsValuesAndDialogs.md) |
| `TextureSourceView` | `uWED/Runtime/UI/Textures` | Texture preview, also animated | yes | [2](ControlsTextures.md) |
| `TextureCard` | `uWED/Runtime/UI/Textures` | Preview with caption, name and info line | yes | [2](ControlsTextures.md) |
| `NameTextureSlot` | `uWED/Runtime/UI/Manipulator` | Offset and texture of a wall side or region surface | no | [2](ControlsTextures.md) |
| `BitmapRegionPanel` | `uWED/Runtime/UI/Textures` | Choosing the cutout of a Bmap or the grid of a font | yes | [3](ControlsBitmaps.md) |
| `BitmapRegionView` | `uWED/Runtime/UI/Textures` | The same without a toolbar | yes | [3](ControlsBitmaps.md) |
| `SharedEditBar` | `uWED/Runtime/UI/Editing` | Edit, Apply, Discard above a Template | yes | [4](ControlsEditing.md) |
| `EditTab`, `EditTabSet` | `uWED/Runtime/UI/Editing` | Template tabs in the Manipulators | no (code only) | [4](ControlsEditing.md) |
| `PropertyPanel`, `PropertyGroup`, `GridField` | `uWED/Runtime/UI/Editing` | Fields of an asset in Manipulator tabs and Inspectors | no (code only) | [Property panel](ControlsPropertyPanel.md) |

All uWED controls are in assembly `uWED.Runtime`. Samples that use `ComboBoxField` also need a reference to `ext`.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **Controls**\
Controls: **Overview** · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)
