[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · **Values and dialogs** · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)

---

# Value fields, combo box and confirm overlay

## NumberStepperField and Vector2StepperField

![A stepper for one value and a pair for two values](images/control-steppers.svg)

**Use it** for numbers that are usually changed by a fixed amount: heights, offsets, counts, angles.

**Why not a `FloatField`:** you would add the two buttons and the step handling to every field. Inside a
Manipulator, the *Step* and *Angle Step* boxes of the window reach every stepper automatically. Setting
`Value` from code raises no event, so loading an item does not look like a user edit.

## AngleDial

![An angle dial next to a stepper](images/control-angledial.svg)

**Use it** where a direction is easier to see than to read, together with a stepper for exact input.

**Why not own code:** it needs own drawing, pointer capture while dragging, snapping and wrapping to 0…360.
The window's *Angle Step* applies to it.

## ComboBoxField and `GenericComboBoxField<T>`

![A combo box with live search](images/control-combobox.svg)

**Use it** for names that are reused across a map, or to pick one object from a long list.

**Why not a `DropdownField`:** a dropdown has no search and cannot accept a new name. The combo box also
reports a change only when an entry is committed, so your code does not run on every key press.

## ConfirmOverlay

![A question box covering a form](images/control-confirm.svg)

**Use it** before discarding, overwriting or resetting something.

**Why not an own popup:** it disables the elements behind it, returns the focus afterwards and closes on
Escape. It is a plain UI element, so it also works in a standalone build, unlike `EditorUtility.DisplayDialog`.

## Interfaces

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

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · **Values and dialogs** · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)
