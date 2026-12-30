# Developing the editor and the standalone version

## Rules

- `Runtime/` code must not reference `UnityEditor`. Anything that needs it lives under `Editor/` and is
  reached through an interface from `Runtime/`.
- Only the entry point (`EditorEntryPoint` for the Editor, `Runtime/Bootstrap` for standalone) constructs
  platform implementations.
- UI elements are built once in the constructor and updated through `Bind()` / `Refresh()`. Do not rebuild
  elements on every change.
- Target Unity 6.3 LTS (C# 9, block-scoped namespaces).

## Adding storage or platform services

1. Declare the interface in `Runtime/` (for example `IAssetStorageService`).
2. Implement it in `Editor/Platform/` for the Editor.
3. Implement it without UnityEditor for standalone and register it in the standalone bootstrap.
4. Resolve it where it is needed from the service locator, never by constructing it.

## Standalone hosts

Besides the services listed in [uWED extension points](../../uWED/Docs/ExtensionPoints.md), a standalone host
has to

- implement `IAssetStorageService` (the Editor uses `uWED.Editor.Platform.EditorAssetStorageService`),
- set `TextureAnimationClock.PumpStarter`, or animated previews stay on their first frame.

## Adding an asset or template type

1. Add the class under `Runtime/Model/Assets` or `Runtime/Model/Templates`, deriving from `TemplateAsset`.
2. Add a registry entry in `AcknexAssetRegistries`.
3. Add property-name mappings for the script import in `AcknexPropertyMaps` / `AcknexAssetPropertyMaps`.
4. Add a layout class with `TemplatePropertyGroup`s (see `TextureTemplateLayout`) and a pane in
   `AcknexTemplateWindowProvider`.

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

## Testing

Unity is the only build environment. Compile and exercise the Template window (browse, edit, apply,
discard), a WDL import and the texture previews after changing the template or bitmap code.
