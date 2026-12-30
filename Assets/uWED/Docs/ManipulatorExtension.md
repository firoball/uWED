[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# Extending a core Manipulator

To add something to the popup of a vertex-based, region, object or way item, derive from the core class and
register a provider. The same hooks exist in all four extendable Manipulators; this page uses
`SegmentManipulator` as the example.

| You want to | Override |
|---|---|
| add rows or controls | `PopulateContent` (call the base first) |
| fill them for the clicked item | `LoadValues` (call the base first) |
| change the item on OK | `WriteBack` (call the base first) |
| show a texture in the built-in slot | `LoadTextureInfo` (not for ways) |
| know how often a name is used | `SetCountByName` |
| replace the plain Name field | `SetNameFieldVisible(false)` and add your own picker |
| add a tab | add a `Tab` to `TabView` in the constructor |

`PopulateContent` runs inside the base constructor. Fields assigned there must not be `readonly`, and
constructor arguments of your class are not stored yet. `OriginalTarget` is the real item, for read-only values.

## Example

The window shows the segment length in tiles, offers to swap the sides on OK and has a second tab.

```csharp
using UnityEngine.UIElements;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Manipulator;

public class MySegmentManipulator : SegmentManipulator
{
    const float TileSize = 64f;

    Label m_tiles;
    Toggle m_flip;

    public MySegmentManipulator(VisualTreeAsset uxml, IManipulatorSettings settings) : base(uxml, settings)
    {
        var tab = new Tab { label = "Advanced" };
        tab.Add(new Label("Own controls go here."));
        TabView.Add(tab);
    }

    protected override void PopulateContent(VisualElement container)
    {
        base.PopulateContent(container);

        m_tiles = new Label();
        m_flip = new Toggle { text = "Swap sides" };
        container.Add(m_tiles);
        container.Add(m_flip);
    }

    protected override void LoadValues(Segment copy)
    {
        base.LoadValues(copy);

        m_tiles.text = $"{OriginalTarget.Length / TileSize:0.##} tiles";
        m_flip.SetValueWithoutNotify(false);
    }

    protected override void WriteBack(Segment target, Segment editedCopy)
    {
        base.WriteBack(target, editedCopy);

        if (m_flip.value)
            target.Flip();
    }
}

public class MySegmentManipulatorProvider : ISegmentManipulatorProvider
{
    public SegmentManipulator Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        => new MySegmentManipulator(uxml, settings);
}
```

Register it before the uWED window opens (see [Extension points](ExtensionPoints.md)):

```csharp
ServiceLocator.Register<ISegmentManipulatorProvider>(new MySegmentManipulatorProvider());
```

A derived data class needs `Clone` overridden as well, so that the edit copy has the derived type.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)
