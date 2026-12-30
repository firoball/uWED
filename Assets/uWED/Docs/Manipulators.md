[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · **Manipulators** · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# Manipulators

A Manipulator is the popup that edits one item: `VertexManipulator`, `SegmentManipulator`,
`RegionManipulator`, `MapObjectManipulator`, `WayManipulator`. All derive from `ManipulatorWindowBase<T>`
(`uWED.Runtime.UI.Manipulator`), `T` being the data class (`IndexedData`).

## Lifecycle

`ManipulatorBinder` reacts to the edit events of `EditorEventBus` and, for every open, calls
`SetProviders(...)`, `SetCountByName(...)` and then `Open(item)` (the Vertex Manipulator only `Open`). The
base class edits a **copy**: `Clone(source)` creates it, `LoadValues(copy)` fills the controls, and on Apply
`WriteBack(target, editedCopy)` copies the values back. Cancel discards the copy. `OriginalTarget` is the
real item, for read-only values `Clone` does not carry.

`PopulateContent` runs once, in the constructor; `LoadValues` runs on every open. Build controls once and
only set values afterwards.

## Members of `ManipulatorWindowBase<T>`

| Member | Kind | Purpose |
|---|---|---|
| `TypeLabel` | abstract property | caption of the window |
| `PopulateContent(container)` | abstract | build the controls once |
| `Clone(source)` | abstract | create the edit copy |
| `LoadValues(copy)` | abstract | copy item values into the controls |
| `WriteBack(target, editedCopy)` | abstract | copy control values into the item |
| `MainTabLabel` | virtual property | caption of the first tab (default `TypeLabel`) |
| `UsesLinearStep`, `UsesAngleStep` | virtual property | show the step settings |
| `AllowsTypeChange` | virtual property | allow the Type dropdown |
| `OnTypeChanged(int)` | virtual | react to a type selection |
| `TabView` | protected | add more tabs |
| `CurrentLinearStep`, `CurrentAngleStep` | protected | shared step values |

## Replacing a Manipulator for an engine format

1. Derive from the core class (not from `ManipulatorWindowBase<T>` directly): the binder expects a
   `SegmentManipulator`, `RegionManipulator`, `MapObjectManipulator` or `WayManipulator`.
2. Override the hooks described below.
3. Return it from the matching provider and register the provider. See [Extension points](ExtensionPoints.md).

Hooks the core Manipulators offer:

- `SetProviders(nameProvider, textureProvider)` (Way: `SetProviders(nameProvider)`) — virtual; called before
  every `Open`.
- `SetCountByName(countByName)` — virtual; number of items carrying each name in the map. The base ignores it;
  override to show usage.
- `LoadTextureInfo(slot, copy)` (Region: `LoadTextureInfo(slot, copy, isFloor)`) — virtual; fills the
  texture slot of the item.
- `PopulateContent`, `LoadValues`, `WriteBack` — call the base first, then add your own.

```csharp
public class MyRegionManipulator : RegionManipulator
{
    public MyRegionManipulator(VisualTreeAsset uxml, IManipulatorSettings settings) : base(uxml, settings) { }

    protected override void LoadValues(Region copy)
    {
        base.LoadValues(copy);
        // set own controls
    }

    protected override void WriteBack(Region target, Region editedCopy)
    {
        base.WriteBack(target, editedCopy);
        // write own controls
    }
}
```

Adding rows, tabs and behavior: [Extending a core Manipulator](ManipulatorExtension.md).
A complete example with shared data: [Tutorial](Tutorial.md).

## Reusable controls

Interfaces and samples of all controls: [controls reference](Controls.md). The ones Manipulators use most:

| Class | Use |
|---|---|
| `NumberStepperField` | number field with `[-][+]` buttons, changed by the shared step |
| `Vector2StepperField` | two steppers |
| `AngleDial` | angle input |
| `NameTextureSlot` | name, offset stepper and texture card; `SetCaption(text)`, `SetOffsetSectionVisible(bool)`, `SetTexture(texture)`; members `OffsetStepper`, `TexturePreview`, `TextureNameValue`, `ScaleValue`, `TextureHintValue` |
| `ComboBoxField` | editable dropdown with search; data from an `IGenericNameProvider<T>` (`Choices`, optional `ItemFactory` and `Sanitizer`); separate component in `ext/GenericComboBoxField` |

## Rules

- Do not rebuild controls per `Open`; set values.
- Layout belongs in USS (`manip-*` classes), not in hard-coded pixels.
- All object-type Manipulators expose the same method shapes; do not leave out a hook another one has.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · **Manipulators** · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)
