[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Extending uWED.Acknex

## Adding a template type

| Step | Where |
|---|---|
| 1. Class deriving from `TemplateAsset` (or `MapObjectTemplate`, `BaseObjectTemplate`) | `Runtime/Model/Templates` |
| 2. Layout class with `TemplatePropertyGroup`s | `Runtime/UI/TemplateEditor` |
| 3. Register `TemplateRegistry<T>` and `TemplateResolver<T>`, and reload the registry when already registered | `AcknexEditorBootstrap.EnsureInitialized` |
| 4. Add a type handler and a create menu entry | `TemplateTypes`, `TemplateAssetMenu` |
| 5. Add an [Inspector](Inspectors.md) | `Editor/AssetInspector` |
| 6. Add the caption and a `TemplatePane<T>`, in the same order | `AcknexTemplateWindowProvider` |
| 7. Script import: type and property mappings | `ScriptData`, `ScriptImporter`, `AcknexPropertyMaps` |

A template that map items link to by name also needs a Manipulator with its provider (see `WallManipulator`)
and an entry in `AcknexTemplateSynchronizer`.

```csharp
public static class ExampleTemplateLayout
{
    public static readonly IReadOnlyList<TemplatePropertyGroup> Groups = new[]
    {
        new TemplatePropertyGroup("General", new[] { "Name", "Frame" }),
        new TemplatePropertyGroup("Flags", new[] { "Ghost", "Sky" }, columns: 2, clearAllButton: true),
    };
}
```

## Adding an asset type

| Step | Where |
|---|---|
| 1. Class deriving from `ClassicAsset` | `Runtime/Model/Assets` |
| 2. Registry property, its entry in the registry and name lists, and `NameReserved` | `AcknexAssetRegistries` |
| 3. Register the registry with `ServiceLocator` (needed by reference fields) | `AcknexEditorBootstrap` |
| 4. Layout | `ClassicAssetLayouts` |
| 5. Type handler and create menu entry | `TemplateTypes`, `TemplateAssetMenu` |
| 6. Inspector | `ClassicAssetInspectors` |
| 7. Caption and pane, in the same order | `AcknexTemplateWindowProvider` |
| 8. Script import mappings | `ScriptData`, `ScriptImporter`, `AcknexAssetPropertyMaps` |

## Testing

Unity is the only build environment. Compile and exercise the Template window (browse, edit, apply,
discard), a WDL import and the texture previews after changing the template or bitmap code.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · **Extending** · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
