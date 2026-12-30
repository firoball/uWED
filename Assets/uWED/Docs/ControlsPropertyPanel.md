[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · **Property panel** · [Assets](ControlsAssets.md)

---

# Property panel and grids

![Property names become fields, a list becomes a grid](images/control-propertypanel.svg)

**Use `PropertyPanel`** when an asset has many properties and each needs an ordinary field. Use **`GridField`**
(created by the panel) for lists that are really tables, such as a blink pattern or one image per direction.

**Why not build the fields yourself:** per property you would create the field, load it, write it to the
working copy, track it for Apply and reload it after Discard. The panel does this from the property name. It
also ignores input while not editing, cleans typed names and shows the value a setter has corrected.

**Build fields yourself** when only one or two values are needed, or they are not stored in an asset.
To replace just one field, override `BuildField` (the [tutorial](Tutorial.md) puts an `AngleDial` there).

## Interfaces and samples

`PropertyPanel` builds one field per named property of an asset and edits it through an edit session. It handles `float`, `int`, `bool`, `string`, enums and references to named assets. `PropertyGroup` describes one titled set of properties, for example a tab. Both are in `uWED/Runtime/UI/Editing`.

| Member | Purpose |
|---|---|
| `new PropertyPanel(assetType, group)` | Fields of a `PropertyGroup`. A second constructor takes the property names directly |
| `PropertyGroup` | `title`, `properties`, `columns`, `clearAllButton`, `placeholders`, `note`, `labels`, `plainIntegers` |
| `Bind(session)` | Shows and edits an `IEditSession`; `null` unbinds |
| `Refresh()`, `SetStep(step)`, `IntegerSteppers` | Reload the fields; step of the float fields; the int steppers |
| `[PropertyFile]` | On a `string` property: keep the text as typed (file names). Other strings are reduced to identifiers |
| `[PropertyGrid(rows, columns)]` | On a list property: shown as a grid whose size comes from two int properties; null means one row or column |
| `CreateGridField(info, grid)` | Override to use a derived `GridField` |
| `BuildField(info)` | Override to add field types; call the base for the rest |
| `CreateReferenceField(type)` | Override to offer a picker for asset references; without it they are skipped |
| `AddRefresher`, `Write`, `ReadValue`, `LabelOf`, `BuildLabeledRow` | Helpers for your own fields |
| `OnReferenceAdded`, `OnReferenceShown`, `OnRefreshed`, `OnEdited` | Hooks for previews that follow the values |

The base constructor calls `BuildField` and `CreateReferenceField`, so constructor arguments of your subclass are not stored yet at that point. Get registries from the `ServiceLocator`. Outside a Manipulator, load `ManipulatorBase.uss` for the row layout.

```csharp
using System;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Editing;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;

public class Door : NamedAsset
{
    [SerializeField] float m_speed = 1f;
    [SerializeField] bool m_locked;
    [SerializeField] string m_file;
    [SerializeField] DoorSound m_sound;

    public float Speed { get => m_speed; set => m_speed = Mathf.Max(0f, value); }
    public bool Locked { get => m_locked; set => m_locked = value; }
    [PropertyFile] public string File { get => m_file; set => m_file = value; }
    public DoorSound Sound { get => m_sound; set => m_sound = value; }
}

public class DoorPanel : PropertyPanel
{
    static readonly PropertyGroup Group = new PropertyGroup("Door", new[] { "Speed", "Locked", "File", "Sound" });

    public DoorPanel() : base(typeof(Door), Group) { }

    protected override IAssetReferenceField CreateReferenceField(Type assetType)
    {
        if (assetType == typeof(DoorSound) && ServiceLocator.TryGet<NamedAssetRegistry<DoorSound>>(out var sounds))
            return new AssetReferenceField<DoorSound>(sounds);
        return null;
    }
}

public class DoorForm : VisualElement
{
    public DoorForm(Door door, Action<Door> save)
    {
        var session = new EditSession<Door>(door, save);

        var bar = new SharedEditBar();
        bar.Bind(session, door.Name);
        Add(bar);

        var panel = new DoorPanel();
        panel.Bind(session);
        panel.SetEnabled(false);
        Add(panel);

        session.StateChanged += () => panel.SetEnabled(session.IsEditing);
    }
}
```

## Grids

`GridField` shows one cell per list entry: number fields for `float` and `int`, toggles for `bool`, pickers for asset references. A derived grid overrides `BuildRow` for the layout and `BuildEditor` for the cells, and uses `AddDisplay` to keep a preview in step with an entry. If it writes another property besides its list, it overrides `TrackProperties` so that Apply saves that one too. `TemplateGridField` does this for bitmap thumbnails.

The list must already have rows × columns entries, so the size properties resize it. The sample is complete: an asset with two grids, a derived grid that captions its rows, the panel using it, and a form with Edit, Apply and Discard. Create it with `new BlinkForm(blink, save)`.

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;

public class Blink : NamedAsset
{
    [SerializeField] int m_lamps = 2;
    [SerializeField] int m_steps = 4;
    [SerializeField] List<bool> m_pattern = new List<bool>();
    [SerializeField] List<float> m_delays = new List<float>();

    public int Lamps { get => m_lamps; set { m_lamps = Mathf.Max(1, value); Resize(); } }
    public int Steps { get => m_steps; set { m_steps = Mathf.Max(1, value); Resize(); } }

    // Rows: Lamps, columns: Steps
    [PropertyGrid(nameof(Lamps), nameof(Steps))]
    public List<bool> Pattern { get => m_pattern; set => m_pattern = value; }

    // One row of Steps columns
    [PropertyGrid(null, nameof(Steps))]
    public List<float> Delays { get => m_delays; set => m_delays = value; }

    void OnEnable() => Resize();

    void Resize()
    {
        Fit(m_pattern, m_lamps * m_steps);
        Fit(m_delays, m_steps);
    }

    static void Fit<T>(List<T> list, int count)
    {
        while (list.Count < count) list.Add(default);
        list.RemoveRange(count, list.Count - count);
    }
}

public class LampGrid : GridField
{
    public LampGrid(PropertyInfo property, PropertyGridAttribute grid, string caption,
        Func<IEditSession> session, Func<bool> isRefreshing)
        : base(property, grid, caption, session, isRefreshing) { }

    protected override VisualElement BuildRow(IList list, Type itemType, int row)
    {
        var element = base.BuildRow(list, itemType, row);
        if (itemType == typeof(bool))
            element.Insert(0, new Label($"Lamp {row + 1}") { style = { minWidth = 56 } });
        return element;
    }
}

public class BlinkPanel : PropertyPanel
{
    public BlinkPanel() : base(typeof(Blink), new[] { "Lamps", "Steps", "Pattern", "Delays" }) { }

    protected override GridField CreateGridField(PropertyInfo info, PropertyGridAttribute grid)
        => new LampGrid(info, grid, LabelOf(info), () => Session, () => IsRefreshing);
}

public class BlinkForm : VisualElement
{
    public BlinkForm(Blink blink, Action<Blink> save)
    {
        var session = new EditSession<Blink>(blink, save);

        var bar = new SharedEditBar();
        bar.Bind(session, blink.Name);
        Add(bar);

        var panel = new BlinkPanel();
        panel.Bind(session);
        panel.SetEnabled(false);
        Add(panel);

        session.StateChanged += () => panel.SetEnabled(session.IsEditing);
    }
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · **Property panel** · [Assets](ControlsAssets.md)
