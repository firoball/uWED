# uWED controls

Reusable UI controls and the classes behind them, with their interfaces, wiring and samples. Controls that
need Acknex data are listed in [`uWED.Acknex/Docs`](../../uWED.Acknex/Docs/TemplateEditorControls.md).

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

## Pages

- [Value fields, combo box, confirm overlay](ControlsValuesAndDialogs.md)
- [Texture display and animation](ControlsTextures.md)
- [Bitmaps and region editing](ControlsBitmaps.md)
- [Shared editing](ControlsEditing.md)
- [Named assets, references and the asset window](ControlsAssets.md)
- [Property panel and grids](ControlsPropertyPanel.md)
