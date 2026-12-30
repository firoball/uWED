[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Extending uWED.Acknex

## Adding a template type

| Step | Where |
|---|---|
| 1. Class deriving from `TemplateAsset` (or `MapObjectTemplate`, `BaseObjectTemplate`) | `Runtime/Model/Templates` |
| 2. Layout class with `AcknexPropertyGroup`s | `Runtime/UI/TemplateEditor` |
| 3. Register `NamedAssetRegistry<T>` and `TemplateResolver<T>`, and reload the registry when already registered | `AcknexEditorBootstrap.EnsureInitialized` |
| 4. Add a type handler and a create menu entry | `AcknexAssetTypes`, `AcknexAssetMenu` |
| 5. Add an [Inspector](Inspectors.md) | `Editor/AssetInspector` |
| 6. Add the caption and a `AcknexPane<T>`, in the same order | `AcknexAssetWindowProvider` |
| 7. Script import: type and property mappings | `ScriptData`, `ScriptImporter`, `AcknexPropertyMaps` |

A template that map items link to by name also needs a Manipulator with its provider (see `WallManipulator`)
and an entry in `AcknexTemplateSynchronizer`.

```csharp
public static class ExampleTemplateLayout
{
    public static readonly IReadOnlyList<AcknexPropertyGroup> Groups = new[]
    {
        new AcknexPropertyGroup("General", new[] { "Name", "Frame" }),
        new AcknexPropertyGroup("Flags", new[] { "Ghost", "Sky" }, columns: 2, clearAllButton: true),
    };
}
```

## Adding an asset type

| Step | Where |
|---|---|
| 1. Class deriving from `FileAsset` | `Runtime/Model/Assets` |
| 2. Registry property, its entry in the registry and name lists, and `NameReserved` | `MediaRegistries` |
| 3. Register the registry with `ServiceLocator` (needed by reference fields) | `AcknexEditorBootstrap` |
| 4. Layout | `MediaLayouts` |
| 5. Type handler and create menu entry | `AcknexAssetTypes`, `AcknexAssetMenu` |
| 6. Inspector | `MediaInspectors` |
| 7. Caption and pane, in the same order | `AcknexAssetWindowProvider` |
| 8. Script import mappings | `ScriptData`, `ScriptImporter`, `AcknexAssetPropertyMaps` |

## Testing

Unity is the only build environment. Compile and exercise the Template window (browse, edit, apply,
discard), a WDL import and the texture previews after changing the template or bitmap code.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
