[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · **Shared editing** · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)

---

# Shared editing

![Edit, change a private copy, then Apply](images/control-sharededit.svg)

**Use it** when a change affects more than the thing that was clicked. A type, template or material used by
many map items should not change while the user is only trying a value.

**Why not write to the asset directly:**

- Every item using the asset would change immediately, with no way back.
- A copy made by hand has to be written back property by property, including lists, then saved and destroyed.
- Apply and Discard have to be enabled, shown and disabled at the right moments.

`EditSession<T>` covers the copy, `SharedEditBar` the buttons, `EditTab` disables the fields until editing
starts, and `EditTabSet` keeps several tabs on one session.

| You have | Use |
|---|---|
| one form | `EditSession<T>` + `SharedEditBar` |
| one tab in a Manipulator | `EditTab` + `EditTabSet` |
| several tabs for one asset | one `EditTabSet` with several `EditTab`s |
| plain properties | put a [`PropertyPanel`](ControlsPropertyPanel.md) into the tab |

Two points that are easy to miss:

- `Apply` writes back **tracked** properties only. `PropertyPanel` tracks its own; call `Track` for fields you
  build yourself.
- Binding another session discards pending edits. Ask with a [`ConfirmOverlay`](ControlsValuesAndDialogs.md)
  first if that should not happen silently (`IsDirty`).

## Interfaces and sample

The sample builds a tab by hand to show each step. The [tutorial](Tutorial.md) shows the shorter way with a
`PropertyPanel`.

| Type | Interface | Wiring |
|---|---|---|
| `EditSession<T>` | `Original`, `Current`, `Track(property)`, `BeginEdit`, `NotifyEditing`, `NotifyEdited`, `Apply`, `Discard`, `IsEditing`, `IsDirty`, `StateChanged`, `BeforeEdit`, `Edited` | `T` is a `ScriptableObject`. `Apply` copies back tracked properties only. Fields write to `Current`. |
| `IEditSession` | The same state without `T` | What the bar and the tabs bind to. |
| `SharedEditBar` | `Bind(session, title)`, `Title`, `Note`, `AddStartAction(text, onClick)` | Offers Edit, then Apply and Discard. Add own ways to start editing, such as Clone & Edit. |
| `EditTab` | `Bar`, `Bind`, `BindContent`, `SetStep`, `Refresh` | A tab with a bar; its content is disabled until editing. Override the last three. |
| `EditTabSet` | `BindSession`, `NotifyAssetChanged`, `IsDirty`, `BeginEdit`, `Apply`, `Discard`, `EditingChanged`, `DirtyChanged`, `Changed` | Subclass it. Binding another session discards pending edits. |

```csharp
using System;
using UnityEngine;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;

/// <summary>Settings shared by all doors that use them.</summary>
public class DoorType : ScriptableObject
{
    [SerializeField] float m_speed = 1f;
    public float Speed { get => m_speed; set => m_speed = value; }
}

/// <summary>The tab editing the speed of a DoorType.</summary>
public class DoorSpeedTab : EditTab
{
    readonly NumberStepperField m_speed;
    EditSession<DoorType> m_session;

    public DoorSpeedTab() : base("Movement", new NumberStepperField())
    {
        m_speed = (NumberStepperField)Content;
        m_speed.ValueChanged += value =>
        {
            if (m_session == null || !m_session.IsEditing)
                return;

            m_session.NotifyEditing();
            m_session.Current.Speed = value;
            m_session.NotifyEdited();
        };
    }

    protected override void BindContent(IEditSession session)
    {
        if (m_session != null)
            m_session.StateChanged -= Refresh;

        m_session = (EditSession<DoorType>)session;
        if (m_session != null)
        {
            m_session.Track(typeof(DoorType).GetProperty(nameof(DoorType.Speed)));
            m_session.StateChanged += Refresh;
        }

        Refresh();
    }

    public override void SetStep(float step) => m_speed.Step = step;

    public override void Refresh()
    {
        if (m_session != null)
            m_speed.Value = m_session.Current.Speed;
    }
}

/// <summary>Binds the door tabs to one DoorType at a time.</summary>
public class DoorTabSet : EditTabSet
{
    readonly Action<DoorType> m_save;

    public DoorSpeedTab Tab => (DoorSpeedTab)EditTabs[0];

    public DoorTabSet(Action<DoorType> save) : base(new EditTab[] { new DoorSpeedTab() })
    {
        m_save = save;
    }

    public void Bind(DoorType door)
    {
        var session = door != null ? new EditSession<DoorType>(door, Save) : null;
        BindSession(session, door != null ? door.name : string.Empty, 0.1f);
    }

    void Save(DoorType door)
    {
        m_save(door);
        NotifyAssetChanged(door);
    }
}
```

Use it by adding `tabSet.Tab` to a `TabView` and calling `tabSet.Bind(door)` when the selection changes.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · **Shared editing** · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)
