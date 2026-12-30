# Shared editing

Part of the [controls reference](Controls.md).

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
