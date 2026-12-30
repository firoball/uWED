[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · **Inspectors** · [Controls](Controls.md)

---

# Custom Inspectors

A custom Inspector replaces Unity's plain field list for your asset in the Unity Editor. The [controls](Controls.md)
are ordinary UI Toolkit elements, so the Inspector can show the same UI as your Manipulator.

**Write one** when an asset has an image region, a direction, a grid or other values that are hard to edit as
numbers, or when its setters have to run: the default Inspector writes the serialized fields directly.

**Editor only.** Put the class into an `Editor` folder or assembly. The controls themselves stay free of
`UnityEditor`, so keep them outside and let the Inspector only host them.

## Shared with the Manipulator

![The Manipulator and the Inspector both host the same tab set](images/shared-ui.svg)

Put everything that edits the **asset** into tabs or panels that know nothing about their window. Each window
keeps only what belongs to it.

| | Manipulator | Inspector |
|---|---|---|
| Edits | a map object, and through the tabs its sprite type | the sprite type |
| Gets the asset from | the name of the object | the selection (`target`) |
| Shared code | `SpriteSettingsPanel`, the two tabs, `SpriteTabSet` | the same classes |
| Code of its own | `SpriteObjectManipulator` | `SpriteTypeInspector` |

The classes are those of the [tutorial](Tutorial.md).

## Parts

| Part | Why |
|---|---|
| `[CustomEditor(typeof(T))]` on a class derived from `UnityEditor.Editor` | tells Unity to use it for `T` |
| `CreateInspectorGUI` | builds and returns the UI Toolkit tree |
| `EditorBootstrap.EnsureInitialized()` | the controls need the services, also if no uWED window was opened |
| `Resources.Load<StyleSheet>("ManipulatorBase")` | row layout of the fields |
| a shared `NamedAssetRegistry<T>` | keeps open Manipulators informed about changes |
| `OnDisable` or `DetachFromPanelEvent` | unsubscribe from events, drop pending edits |

## Two ways to edit

| | Edit and Apply | Direct |
|---|---|---|
| Session | `new EditSession<T>(asset, markDirty)` | `new EditSession<T>(asset, markDirty, direct: true)` |
| Behaves like | the Manipulator tabs | the default Inspector |
| Changes are saved | with *Apply* | at once |
| Unity Undo | not included | record it in `BeforeEdit` |
| Use for | assets that many map items share | quick tweaking |

**Edit and Apply:** host your `EditTab`s in a `TabView`. The [tutorial](Tutorial.md#step-5-a-custom-inspector)
has a complete example.

**Direct:** bind a `PropertyPanel`. This sample uses `Door` and `DoorPanel` from
[Property panel](ControlsPropertyPanel.md):

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Editor.Bootstrap;
using uWED.Runtime.Editing;

[CustomEditor(typeof(Door))]
public class DoorInspector : UnityEditor.Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        EditorBootstrap.EnsureInitialized();

        var root = new VisualElement();
        var style = Resources.Load<StyleSheet>("ManipulatorBase");
        if (style != null)
            root.styleSheets.Add(style);

        var door = (Door)target;
        var session = new EditSession<Door>(door, EditorUtility.SetDirty, direct: true);
        session.BeforeEdit += () => Undo.RecordObject(door, "Edit Door");

        var panel = new DoorPanel();
        panel.Bind(session);
        root.Add(panel);

        Undo.UndoRedoCallback reload = panel.Refresh;
        root.RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += reload);
        root.RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= reload);
        return root;
    }
}
```

If a registry holds the asset, pass its `MarkDirty` instead of `EditorUtility.SetDirty`.

`uWED.Acknex` builds its template and asset Inspectors this way, from the same property groups as its
Manipulator tabs.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · **Inspectors** · [Controls](Controls.md)
