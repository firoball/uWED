[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · **Extension points** · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# Extension points

uWED core knows nothing about engine formats. Everything format-specific, and everything platform-specific,
is supplied as a service registered with `ServiceLocator` (`uWED.Runtime.Platform`):

```csharp
ServiceLocator.Register<ISegmentManipulatorProvider>(new MySegmentManipulatorProvider());
```

Registering a type twice replaces the first registration. Core reads services in two ways:

- `ServiceLocator.Get<T>()` throws `InvalidOperationException` if `T` is missing. These services are **required**.
- `ServiceLocator.TryGet<T>(out ...)` falls back to default behavior if `T` is missing. These are **optional**.

Register before the editor window is created: the Manipulators are constructed once, when the window opens
(`ManipulatorBinder`), and the toolbar and menus are built from what is registered at that moment. In the
Editor, do it from an `[InitializeOnLoad]` class that first calls `EditorBootstrap.EnsureInitialized()`
(see `AcknexEditorBootstrap`).

## Required: platform services

Registered by the host. `EditorBootstrap` does this for the Unity Editor; a standalone host must register its
own implementations before starting `UwedBootstrap`.

| Interface | Namespace | Purpose |
|---|---|---|
| `IPrefsProvider` | `uWED.Runtime.Platform` | persistent settings (steps, window state) |
| `IFileDialog` | `uWED.Runtime.Platform` | open/save dialogs used by the File menu |
| `IDefaultsProvider` | `uWED.Runtime.Platform` | wire and region surface materials for the 2D drawers; `DefaultsProvider` is the built-in implementation |

`IMapUsageProvider` (`uWED.Runtime.UI.Manipulator`) is registered by `UwedBootstrap` itself from the open
map; an extension only consumes it.

## Optional: engine extension services

None of these is required. Core registers none of them; without an extension the editor shows the plain
base behavior.

| Interface | Namespace | Without it |
|---|---|---|
| `ISegmentManipulatorProvider` | `uWED.Runtime.UI.Manipulator` | base `SegmentManipulator` opens |
| `IRegionManipulatorProvider` | same | base `RegionManipulator` opens |
| `IMapObjectManipulatorProvider` | same | base `MapObjectManipulator` opens |
| `IWayManipulatorProvider` | same | base `WayManipulator` opens |
| `IManipulatorTypeProvider` | same | no Type dropdown in any Manipulator |
| `IAssetWindowProvider` | same | the asset toolbar menu is hidden |
| `ITextureInfoProvider` | `uWED.Runtime.UI.Textures` | info panel shows no textures |
| `IDefaultNameProvider` | `uWED.Runtime.UI.Inspector` | unnamed items display "(default)" |
| `IItemColorProvider` | `uWED.Runtime.Core.Drawers` | items are drawn in the default colors |
| `IRegionSurfaceProvider` | `uWED.Runtime.Platform` | floors are not textured |
| `IFileMenuExtension` | `uWED.Runtime.Platform` | no extra File menu entries |

There is no provider for `VertexManipulator`; it is always the core class. Register only what the format
needs: each interface is independent.

## Manipulator providers

`ISegmentManipulatorProvider`, `IRegionManipulatorProvider`, `IMapObjectManipulatorProvider` and
`IWayManipulatorProvider` have the same shape. `ManipulatorBinder` calls `Create` once when the editor
window is built and keeps the returned window for every item of that kind, so it must work for any
`Segment` (or `Region`, `MapObject`, `Way`), not one specific item. The returned class must derive from
the matching core Manipulator.

```csharp
public class MySegmentManipulatorProvider : ISegmentManipulatorProvider
{
    public SegmentManipulator Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        => new MySegmentManipulator(uxml, settings);
}
```

Collaborators the Manipulator needs (registries, resolvers) are passed to the provider's constructor and
forwarded in `Create`; see `AcknexSegmentManipulatorProvider`. How to write the Manipulator itself:
[Manipulators](Manipulators.md).

## `IManipulatorTypeProvider`

Fills the Type dropdown that edits `IndexedData.TypeId`. It is queried on every `Open()` of a Manipulator,
so the list may change between opens. Return null or an empty list for data types that need no selector.

```csharp
public class MyTypeProvider : IManipulatorTypeProvider
{
    public IReadOnlyList<ManipulatorTypeOption> GetOptions(Type dataType)
    {
        if (dataType != typeof(MapObject))
            return null;

        return new[]
        {
            new ManipulatorTypeOption(1, "Thing"),
            new ManipulatorTypeOption(2, "Actor"),
        };
    }
}
```

The dropdown shows each option as `{Id} - {Label}`. Ids need not be contiguous. A Manipulator reacts to the
selection by overriding `OnTypeChanged(int newTypeId)`.

## `IAssetWindowProvider`

Opens a modal window for the extension's assets. `MenuTitle` is the label of the toolbar menu, `AssetTypes`
lists the display names in menu order, and `Create` builds an `IAssetWindow` (an `Element` to add to the
dialog container and `Open(IMapUsageProvider usage, int typeIndex)`). Requires `IMapUsageProvider`, which
`UwedBootstrap` registers. The toolbar menu appears only if both services exist. For a window over named
assets use `AssetWindow`, see [Controls: assets](ControlsAssets.md).

## Info panel and drawing services

- `ITextureInfoProvider` — returns the textures of a segment (`GetSegmentTextures`), region
  (`GetRegionTextures`) and object (`GetObjectTexture`). Called on every hover change: it must be cheap and
  must not create anything. Report a missing texture as a default `TextureInfo`, never as an error. Raise
  `TexturesChanged` when results may have changed.
- `IDefaultNameProvider` — `GetDefaultName(Type itemType, int typeId)` returns the name an unnamed item
  stands for, or null.
- `IItemColorProvider` — `GetColor(Type itemType, int typeId)` returns a color for the item, or null for the
  default. Hover, selection, drag and highlight colors take priority.
- `IFileMenuExtension` — `Entries` is a list of `FileMenuEntry(label, action)`, shown between "Save as..."
  and "Exit".

## `IRegionSurfaceProvider`

Tells the Regions mode how to texture floors (see [Region surfaces](Architecture.md#region-surfaces)).

- `TryGetSurface(region, surface, objects, out parameters)` returns false if the surface has no texture. It
  must be cheap and must not create anything. `surface` is `Floor` or `Ceiling`; the map view asks for floors.
- `SurfacesChanged` must be raised when the result for the same input may differ, for example after a texture
  or definition was edited. The drawer caches the parameters until then.

| `RegionSurfaceParameters` | Meaning |
|---|---|
| `Texture` | an `ITextureSource`; its `DisplayTexture` is drawn and may change for animation |
| `UvRowU` | texel column of a point (x, y) in map view coordinates: `x * U.x + y * U.y + U.z` |
| `UvRowV` | texel row counted from the top of the image, computed the same way |
| `Brightness` | factor on the image colors; 1 leaves them unchanged |

Texels wrap at the image size. One image on all floors, one texel per map view unit, image top to the north:

```csharp
public class SingleImageSurfaceProvider : IRegionSurfaceProvider, ITextureSource
{
    public SingleImageSurfaceProvider(Texture2D image) => DisplayTexture = image;

    public Texture2D DisplayTexture { get; }

    // The image and the parameters never change.
    public event Action DisplayTextureChanged { add { } remove { } }
    public event Action SurfacesChanged { add { } remove { } }

    public bool TryGetSurface(Region region, RegionSurface surface, IReadOnlyList<MapObject> objects,
        out RegionSurfaceParameters parameters)
    {
        parameters = new RegionSurfaceParameters
        {
            Texture = this,
            UvRowU = new Vector3(1f, 0f, 0f),
            UvRowV = new Vector3(0f, -1f, 0f),
            Brightness = 1f
        };
        return surface == RegionSurface.Floor;
    }
}
```

```csharp
ServiceLocator.Register<IRegionSurfaceProvider>(new SingleImageSurfaceProvider(image));
```

## Checklist for a new engine extension

1. Create an assembly referencing uWED's runtime assembly, with its own `Runtime/` and `Editor/` split.
2. Register services in an `[InitializeOnLoad]` class that first calls `EditorBootstrap.EnsureInitialized()`
   and re-registers if the services are missing (the registry persists across window reopenings, not
   across `ServiceLocator.Clear()`).
3. Register only the optional services you need.
4. For standalone, repeat step 2 from the standalone host without UnityEditor code.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · **Extension points** · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)
