# Value fields, combo box and confirm overlay

Part of the [controls reference](Controls.md).

| Control | Interface | Wiring |
|---|---|---|
| `NumberStepperField` | `Value`, `Step`, `ValueChanged(float)`, `SetFieldsEnabled(bool)` | The [-] and [+] buttons change by `Step`; typing is not snapped. Setting `Value` raises no event. |
| `Vector2StepperField` | `Value`, `Step`, `XLabel`, `YLabel`, `ValueChanged(Vector2)`, `XField`, `YField`, `SetXEnabled`, `SetYEnabled` | As above, per axis. `Add()` puts further elements at the end of the row. |
| `AngleDial` | `Value` (degrees, 0 = right, 90 = up), `Step`, `ValueChanged(float)` | Setting `Value` raises no event, so a dial and a stepper can update each other. |
| `ComboBoxField` | `Choices`, `value`, `Refresh()`, `SetValueWithoutNotify`, `AllowAdd`, `AllowDelete` | `ChangeEvent<string>` fires on commit only, not while typing. Call `Refresh()` after changing the list in place. |
| `GenericComboBoxField<T>` | Adds `ItemFactory`, `DetailViewBuilder`, `AllowDetailMode` | Items are matched by `ToString()`. UI Builder needs a concrete subclass. |
| `ConfirmOverlay` | `Show(message, options)`, `Close()`, `IsOpen`, `Message`, `Shown`, `Block(...)`, `FallbackFocus`, `Closed` | Add it last so it covers its parent. `Block` disables elements while open. Escape closes without choosing. |

```csharp
using System;
using System.Collections.Generic;
using UI.Controls;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;

/// <summary>Form for a light: name, height, position and facing direction.</summary>
public class LightForm : VisualElement
{
    readonly ComboBoxField m_name = new ComboBoxField { AllowDelete = false };
    readonly NumberStepperField m_height = new NumberStepperField { Step = 8f };
    readonly Vector2StepperField m_position = new Vector2StepperField { Step = 16f };
    readonly NumberStepperField m_angle = new NumberStepperField { Step = 45f };
    readonly AngleDial m_dial = new AngleDial { Step = 45f };
    readonly ConfirmOverlay m_confirm = new ConfirmOverlay();

    public event Action<string> NameChanged;
    public event Action<float> HeightChanged;
    public event Action<Vector2> PositionChanged;
    public event Action<float> AngleChanged;

    public LightForm(IList<string> names)
    {
        var fields = new VisualElement();
        m_name.Choices = names;
        m_name.RegisterValueChangedCallback(evt => NameChanged?.Invoke(evt.newValue));
        m_height.ValueChanged += v => HeightChanged?.Invoke(v);
        m_position.ValueChanged += v => PositionChanged?.Invoke(v);
        m_angle.ValueChanged += v => { m_dial.Value = v; AngleChanged?.Invoke(v); };
        m_dial.ValueChanged += v => { m_angle.Value = v; AngleChanged?.Invoke(v); };

        fields.Add(m_name);
        fields.Add(m_height);
        fields.Add(m_position);
        fields.Add(m_angle);
        fields.Add(m_dial);
        fields.Add(new Button(AskReset) { text = "Reset" });
        Add(fields);

        m_confirm.Block(fields);
        Add(m_confirm);
    }

    void AskReset() => m_confirm.Show("Reset height and angle?", new[]
    {
        new ConfirmOption("Reset", ResetValues),
        new ConfirmOption("Cancel", null),
    });

    void ResetValues()
    {
        m_height.Value = 0f;
        m_angle.Value = 0f;
        m_dial.Value = 0f;
        HeightChanged?.Invoke(0f);
        AngleChanged?.Invoke(0f);
    }
}
```
