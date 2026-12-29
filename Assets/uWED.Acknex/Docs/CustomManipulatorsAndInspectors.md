# Custom manipulators and inspectors

## Manipulator window

Derive from `ManipulatorWindowBase<T>` (`uWED.Runtime.UI.Manipulator`), where `T` is an `IndexedData`.
The base class owns the edit lifecycle on a copy of the target.

Required members:

| Member | Purpose |
|---|---|
| `TypeLabel` | caption of the window |
| `PopulateContent(container)` | build the controls once |
| `Clone(source)` | create the edit copy |
| `LoadValues(copy)` | copy values into the controls |
| `WriteBack(target, editedCopy)` | copy control values back |

Optional: `MainTabLabel`, `UsesLinearStep`, `UsesAngleStep`, `AllowsTypeChange`, `OnTypeChanged`. Extra
tabs are added through the protected `TabView`.

```csharp
public class ExampleManipulator : ManipulatorWindowBase<Segment>
{
    NumberStepperField m_height;

    public ExampleManipulator(VisualTreeAsset uxml, IManipulatorSettings settings) : base(uxml, settings) { }

    protected override string TypeLabel => "Example";
    protected override Segment Clone(Segment source) => source.Clone();

    protected override void PopulateContent(VisualElement container)
    {
        m_height = new NumberStepperField();
        container.Add(m_height);
    }

    protected override void LoadValues(Segment copy) { /* m_height.value = ... */ }
    protected override void WriteBack(Segment target, Segment edited) { /* target.X = m_height.value; */ }
}
```

Register the manipulator by implementing the matching provider interface (`ISegmentManipulatorProvider`,
`IRegionManipulatorProvider`, `IMapObjectManipulatorProvider`, `IWayManipulatorProvider`). The Acknex
providers are `AcknexSegmentManipulatorProvider` and its siblings.

## Template tabs in a manipulator

Use `TemplateTabSet<T>` with a layout's `Groups`: it creates one `TemplateTab` per group, binds them to a
`TemplateEditSession` and shows the usage text. See `WallManipulator` for a complete example.

## Name and texture slot

`NameTextureSlot` shows a texture preview with an optional caption (`SetCaption`), the name label, scale
and the offset stepper (`OffsetStepper`, hidden with `SetOffsetSectionVisible(false)`). `SetTexture` sets the
preview.

## Template window provider

`ITemplateWindowProvider` lists `TemplateTypes` and creates the `ITemplateWindow`. The Acknex provider
builds one `TemplateTypePane<T>` per type with its layout groups, a noun for messages and a compact row
builder.
