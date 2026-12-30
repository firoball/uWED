[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · **Assets**

---

# Named assets, references and the asset window

![A reference picker and the asset window](images/control-assets.svg)

A **named asset** is data that map items or other assets refer to by name. The registry is the single list of
all assets of one type; the controls on this page read from it.

| Need | Use |
|---|---|
| a property that points to another asset | `AssetReferenceField<T>` |
| a filterable list with a New button | `NamedAssetBrowser<T>` |
| a complete management window | `AssetWindow` with one `AssetPane<T>` per type |

**Why not a `List<T>` and a dropdown:** the registry keeps names unique and loads and saves through the host's
storage, so the same code works outside the Unity Editor. Open pickers update when an asset is added, renamed
or deleted.

Names are stored in lower case and reduced to `a`–`z`, `0`–`9` and `_`.

## Interfaces and samples

| Type | Location | Interface | Wiring |
|---|---|---|---|
| `NamedAsset` | `uWED/Runtime/Registry` | `Name`, `IsGenerated` | Base of your asset types. |
| `NamedAssetRegistry<T>` | `uWED/Runtime/Registry` | `Get`, `Choices`, `Create`, `Clone`, `Rename`, `Delete`, `MarkDirty`, `AssetChanged`, `ListChanged`, `BeginBatch`, `EndBatch` | Needs an `IAssetStorageService`, optionally with `IBatchableAssetStorage`. Also usable as a name provider for combo boxes. |
| `AssetReferenceField<T>` | `uWED/Runtime/UI/Editing` | `Value`, `SetValue`, `SetExcluded`, `ValueChanged` | Takes a registry. Override `BuildDetailRow` for own list rows. UI Builder cannot list it (generic). |

```csharp
using UnityEngine.UIElements;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;

/// <summary>A sound that doors can refer to.</summary>
public class DoorSound : NamedAsset { }

/// <summary>Creates a DoorSound if needed and lets the user pick one.</summary>
public class DoorSoundPicker : VisualElement
{
    public DoorSoundPicker(IAssetStorageService storage)
    {
        var sounds = new NamedAssetRegistry<DoorSound>(storage);
        var creak = sounds.Get("creak") ?? sounds.Create("creak");

        var field = new AssetReferenceField<DoorSound>(sounds);
        field.SetValue(creak);
        field.ValueChanged += sound => UnityEngine.Debug.Log(sound != null ? sound.Name : "no sound");
        Add(field);
    }
}
```

`EditorAssetStorageService` (`uWED/Editor/Platform`) stores these assets in Unity’s AssetDatabase, one subfolder per type. Pass the root folder: `new EditorAssetStorageService("Assets/Map/Sounds")`.

## Asset window

A window that lists, edits, creates, renames, clones and deletes named assets, one asset type per pane. All three classes are in `uWED/Runtime/UI/Editing`.

| Class | Use | Interface |
|---|---|---|
| `AssetWindow` | the overlay window with list, editor and Apply / Discard / Close | `AssetWindow(uxml, settings, panes, title, itemNoun)`, `Open(usage, typeIndex)`, `Element` |
| `AssetPane<T>` (abstract) | list, title and Name row for one type | `AddEditor`, `CanRename`, `IsUnused`, `BindEditor`, `IsDirty`, `Apply`, `Discard` |
| `NamedAssetBrowser<T>` | filterable list with a New button, usable alone | `Refresh`, `Select`, `Selected`, `SelectionChanged`, `AddRequested` |

Wiring: subclass `AssetPane<T>`, hand the panes to an `AssetWindow`, and register an `IAssetWindowProvider` with `ServiceLocator` to get the toolbar menu. `T` derives from `NamedAsset`.

```csharp
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;

public class DoorSound : NamedAsset { }

public class DoorSoundPane : AssetPane<DoorSound>
{
    public DoorSoundPane(NamedAssetRegistry<DoorSound> registry)
        : base("Door Sound", registry, sound => new Label(sound.Name), "sound") { }

    protected override bool CanRename(DoorSound sound, out string note)
    {
        note = sound.Name == "default" ? "The default sound is fixed." : string.Empty;
        return sound.Name != "default";
    }
}

public class DoorSoundWindowProvider : IAssetWindowProvider
{
    readonly NamedAssetRegistry<DoorSound> m_registry;

    public DoorSoundWindowProvider(NamedAssetRegistry<DoorSound> registry) => m_registry = registry;

    public string MenuTitle => "Assets";

    public IReadOnlyList<string> AssetTypes { get; } = new[] { "Door Sound" };

    public IAssetWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        => new AssetWindow(uxml, settings, new IAssetPane[] { new DoorSoundPane(m_registry) }, "Sounds", "sound");
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · [Textures](ControlsTextures.md) · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · **Assets**
