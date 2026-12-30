[Home](README.md) · [Concepts](Concepts.md) · **Architecture** · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# uWED architecture

uWED is a 2D map editor built from UI Toolkit elements. It runs inside a Unity `EditorWindow` today and is
structured to run standalone later. Everything format-specific (Acknex, other engines later) plugs in from outside.

![uWED overview: hosts, ServiceLocator, core, event bus and engine extensions](images/overview.svg)

The diagram shows the four parties and how they meet: a **host** (Unity Editor or standalone) registers the
required platform services; the **core** looks services up through the `ServiceLocator` and talks internally
over the `EditorEventBus`; an **engine extension** registers optional providers, derives from the core
Manipulators and listens to bus events. The core never references an extension, and an extension never
references a host.

## Layers

```
Editor/                    UnityEditor-only: window, prefs, dialogs, map asset, asset inspector
Runtime/Bootstrap/         UwedBootstrap: builds the whole UI and wires it (no UnityEditor)
Runtime/Platform/          interfaces to the host + ServiceLocator + DocumentState
Runtime/Core/              map model, map container, modes, drawers, IO interfaces, geometry
Runtime/UI/                view, binders, event bus, inspector panels, manipulators, editing and texture controls
Runtime/Registry/          named assets, their registry and storage interfaces
Runtime/Editing/           edit sessions and property attributes
Runtime/Bitmaps/           8-bit image decoding, file lookup, cutout cache
Runtime/Formats/           map file formats (WMP)
Runtime/Resources/         shaders of the map view
```

Namespaces follow the folders below `Assets/uWED`: `Runtime/UI/Manipulator` is `uWED.Runtime.UI.Manipulator`.

Dependencies point one way: `Editor` → `Runtime/Bootstrap` → `UI` → `Core` → `Platform`. `Runtime/` never
references `UnityEditor`.

## Startup

1. The host creates the platform services and registers them with `ServiceLocator`
   (`EditorBootstrap`: `IPrefsProvider`, `IFileDialog`, `IDefaultsProvider` as `DefaultsProvider`). Engine extensions register their
   services the same way (see [Extension points](ExtensionPoints.md)).
2. `EditorEntryPoint.CreateGUI` creates `UwedBootstrap(rootVisualElement, closeAction)`.
3. `UwedBootstrap` clears the event bus, instantiates the UXML, creates `InfoPanel`, `MeshPreviewPanel`,
   `EditorHelp`, `StatisticsPanel` and `EditorView` (in that order: elements that react to view events must
   exist first), registers the view's `IMapUsageProvider`, then creates the four binders and raises
   `LoadPrefs`.
4. On close the entry point raises `SavePrefs` (also before an assembly reload) and disposes the preview panel.

## ServiceLocator

`ServiceLocator` (`uWED.Runtime.Platform`) is a static type-to-instance dictionary: `Register<T>`,
`Get<T>` (throws when missing), `TryGet<T>` (optional), `Clear`. It is how the core obtains anything it must
not construct itself: host services (prefs, dialogs, materials) and extension services (providers). A
registration is keyed by the interface type and persists for the Editor session, across window reopenings.
Every service and whether it is required is listed in [Extension points](ExtensionPoints.md).

Rule: only the bootstrap classes construct implementations and register them.

## Providers

A *provider* is an interface the core calls to ask the format layer something it cannot know, or to swap a
core class for a derived one. There are three kinds, all registered with `ServiceLocator`:

- **Factories** (`ISegmentManipulatorProvider` and siblings) — return the Manipulator subclass to open.
- **Queries** (`ITextureInfoProvider`, `IDefaultNameProvider`, `IItemColorProvider`,
  `IManipulatorTypeProvider`, `IRegionSurfaceProvider`) — answer a question about an item; may be called very
  often and must be cheap.
- **Contributions** (`IFileMenuExtension`, `IAssetWindowProvider`) — add UI entries.

The core registers none of them, and each has a fallback; the exact behavior is in
[Extension points](ExtensionPoints.md).

## Event bus

`EditorEventBus.Instance` is the editor-wide channel between parts that must not reference each other. It is
replaced by a fresh instance on `EditorEventBus.Clear()` (at startup), so every subscriber must subscribe
after that. Events are public readonly fields:

- `BusEvent`, `BusEvent<T>`, `BusEvent<T1,T2>` — transient: reach only current subscribers.
- `ReplayEvent<T>` — remembers the last value and hands it to every new subscriber immediately; for state a
  control must mirror.

| Event | Kind | Raised by | Handled by |
|---|---|---|---|
| `ToggleSnapping` (`bool?`, null toggles) | replay | `EditorView`, `KeyBinder` | `MenuBinder` |
| `ScaleGrid` (float) | replay | `GridManipulator` | `MenuBinder` |
| `LockAngle` (float) | replay | `EditorView` | `MenuBinder` |
| `ToggleGrid` (`bool?`) | replay | `GridManipulator`, `KeyBinder` | `MenuBinder` |
| `ViewChanged` (`EditorStatus.View`) | replay | `EditorInterface` | `MenuBinder`, `RegionDrawer` |
| `BrightnessChanged` (float, -1..1) | replay | `EditorInterface` | `MenuBinder`, `RegionDrawer` |
| `ModeChanged` (`EditorStatus.Mode`) | replay | `EditorManipulator`, `KeyBinder` | `MenuBinder`, `InspectorBinder` |
| `ConstructionModeChanged` | replay | `EditorManipulator` | `InspectorBinder` |
| `MouseMoved` (snapped world position) | transient | `EditorManipulator` | `InspectorBinder` |
| `CursorInfoChanged` | transient | drawers | `InspectorBinder` |
| `RegionMeshChanged` (Mesh) | transient | not raised at present | `InspectorBinder` (mesh preview) |
| `EditObject/EditVertex/EditSegment/EditRegion/EditWay` | transient | the modes | `ManipulatorBinder` |
| `ItemEdited` | transient | `ManipulatorWindowBase` on Apply | `EditorManipulator` |
| `MapChanged` (`MapChangedArgs`) | transient | `EditorManipulator` | extensions and panels |
| `FitViewToWindow`, `CenterView` | transient | `KeyBinder`, `EditorEntryPoint` | `EditorView` |
| `ZoomChanged` (`bool?`) | transient | `ContentZoomer`, `KeyBinder` | `ContentZoomer`, `GridManipulator` |
| `LoadMap`, `WriteMap` (loader/writer, name) | transient | file dialog, entry point | `EditorManipulator` |
| `LoadPrefs`, `SavePrefs` (`IPrefsProvider`) | transient | `UwedBootstrap` | `EditorManipulator`, `EditorView`, `GridManipulator`, `ManipulatorSettings` |
| `HighlightObjects`, `ClearHighlights` | transient | `EditorEntryPoint` (public API) | drawers |

Conventions: raise an event for something that happened, not to call a method on a known object; unsubscribe
or accept that the bus lives as long as the window; new events follow the existing shape.

### Map change notification

`MapData.Changed` fires synchronously on every change. `EditorManipulator` collects the combined
`MapChangeFlags` (`Loaded`, `Added`, `Removed`, `Assigned`, `Edited`) and raises **one** `MapChanged` per
editor update through the UI scheduler, so removing a vertex with its segments produces a single event.
`MapChangedArgs` carries the flags, the `IMapUsageProvider` and a `ScopeId`.

`EditorEntryPoint` (Editor assembly) offers `IsOpen` and the static events `Opened` and `Closed` for code
living outside the window. Opening the window replaces the bus, so subscribe to bus events from `Opened`,
and check `IsOpen` when subscribing late.

## Map data

How map items relate to assets: [Concepts](Concepts.md).

- Model: `Vertex`, `Segment`, `Region`, `MapObject`, `Way`, all deriving from `IndexedData`
  (`Index`, `TypeId`). `TypeId` is opaque to the core; a format layer gives it meaning.
- `MapDataSet` is the serializable store: five lists (objects, ways, vertices, segments, regions).
- `MapData` wraps a `MapDataSet`: read-only list views, `Add`/`Remove` overloads per type (removing a vertex
  also removes its segments), `FindSegment(s)`, `FindWay`, `Min`/`Max` bounds, name counts per type, and the
  `Changed` event.
- IO: `IMapLoader.Load(name)` fills `Data`; `IMapWriter.Write(name)` saves its `Data`. Implementations:
  `Formats/Wmp` (`MapWmpLoader`/`Writer`) and the Editor's `MapAssetLoader`/`Writer`.
  `IPrefsProvider.GetMapLoader/GetMapWriter` supplies the default pair.
- `ScopeId` (resource + script) names the folder scope in which names are unique; currently always
  `ScopeId.Default`.
- `DocumentState.Instance` holds the loaded script and map name for display.

## Modes

The editor has four modes (`EditorStatus.Mode`): Objects, Segments, Regions, Ways. Each is a class deriving
from `BaseEditorMode` that owns one drawer and implements the user interaction for its item type:
`ObjectMode`, `SegmentMode`, `RegionMode`, `WayMode`. Hotkeys: O, S, R, W.

`BaseEditorMode(mapData, drawer)` disables the drawer and calls `Initialize()`. Hooks, all virtual with
no-op defaults:

| Hook | Called for |
|---|---|
| `StartDrag(alt)` → bool, `FinishDrag(pos)`, `AbortDrag()` | left button pressed on an item |
| `StartConstruction(pos)` → bool, `ProgressConstruction(pos)` → bool, `RevertConstruction()` → bool | left click on empty space; return true when finished or reverted completely |
| `EditObject(view)` | right click: raise the `Edit*` event for the hovered item |
| `DeleteObject()` | ctrl + right click |
| `ModifyObject(pos, view)`, `ModifyObjectAlt(pos, view)` | middle click, with ctrl |
| `StartSelection`, `FinishSelection`, `SingleSelection`, `ClearSelection()` | box and single selection |

`EditorManipulator` (a `MouseManipulator` on the `EditorView`) owns the four modes, the `MapData` and the
interaction state machine `EditorStatus.Construct` (Idle, Constructing, Dragging, Selecting, Moving). It
translates mouse events into mode calls according to that state, shows exactly one mode's drawer at a time
(`SetMode`) and raises `ModeChanged` and `ConstructionModeChanged`. Hotkey and menu changes reach it through
`EditorInterface`.

## Drawers

`BaseEditorDrawer` is an `ImmediateModeElement` with one subclass per mode (`ObjectDrawer`, `SegmentDrawer`,
`RegionDrawer`, `WayDrawer`), added as children of the view. Its sealed `ImmediateRepaint` runs the frame:
`PreEditorRedraw` → hover test → item drawing → `PostEditorRedraw`. A drawer holds the mode's `CursorInfo`
(near/hover/selected vertices, objects, segments, regions, the contour under the cursor, validity flags) and
raises `CursorInfoChanged` when it changes; `InspectorBinder` shows it in the info panel.

Extension seams in the drawer: `SetObjectColor`, `SetSegmentColor`, `SetVertexColor`, `SetWaypointColor`,
`SetWaySegmentColor`, `SetObjectAngle` (virtual), the `IItemColorProvider` through `TypeColor`, and
`IsHighlightEnabled` for `HighlightObjects`. Hover, selection, drag and highlight colors take priority over
the provider's color. Drawing helpers: `DrawLine`, `DrawPoint`, `DrawCircle`, `DrawArrow`. Materials come from
`IDefaultsProvider`.

### Region surfaces

`RegionDrawer` textures floors with the data of an `IRegionSurfaceProvider`
(see [Extension points](ExtensionPoints.md#iregionsurfaceprovider)). The toolbar selects the view
(`EditorStatus.View`):

| View | Floors drawn |
|---|---|
| Construct (default) | the hovered area; a flat hover color if it has no texture |
| Design | all areas with a Region; a hover color layer on the hovered one, highlighted Regions tinted |

Both apply in the Regions mode. The *Light* slider adds `BrightnessChanged` to the brightness of textured
floors.

The drawer keeps the work per repaint small:

- Contours are triangulated when the mode is entered. Each area keeps its mesh positions and triangles.
- In the Design view, the areas of all Regions with the same name and type share one mesh and one draw call.
  The meshes are rebuilt after `MapData.Changed`, the surface parameters also after `SurfacesChanged`.
- The hover mesh is copied only when the hovered contour changes.
- An animated texture causes a repaint; meshes and parameters stay.

The shader is `Runtime/Resources/uWED/RegionSurface.shader`. It uses the vertex position (map view
coordinates) to find the texel, so the meshes carry no UVs.

## View

`EditorView` (a `GridView`) provides the coordinate transforms (`WorldToScreenSpace`, `ScreenToWorldSpace`,
`ScaleScreenToWorld`), snapping (`SnapWorldPos`, `SnapAngle`, `ToggleSnapping`, `LockAngle`) and fit/center.
`ContentDragger`, `ContentZoomer`, `ContentKeyPanner` and `GridManipulator` provide pan, zoom and the grid;
`GridBackground` draws it. `EditorInterface` receives the toolbar changes and forwards them.

## Binders

Binders connect UI to events; they hold no domain logic.

| Binder | Role |
|---|---|
| `MenuBinder` | toolbar and menus: mode, view, light, grid, snapping, angle lock, File menu (+ `IFileMenuExtension`), Template window entry |
| `KeyBinder` | hotkeys (C, F, G, P, +/-, O/S/R/W) raised as bus events; trickle-down on the root |
| `InspectorBinder` | info panel, mesh preview and statistics from cursor, mode and map events |
| `ManipulatorBinder` | creates the five Manipulators (through the providers) and opens them on the `Edit*` events |

## Manipulators and inspectors

The Manipulator windows are described in [Manipulators](Manipulators.md). The info panel (`InfoPanel`,
`InfoPanelViews`, `DetailViewBase`) shows the hovered or selected item; textures, default names and colors
come from `ITextureInfoProvider`, `IDefaultNameProvider` and `IItemColorProvider`.

Unity Inspectors for assets are described in [Custom Inspectors](Inspectors.md).

## Named assets and editing

Format extensions share these parts, described in the [controls reference](Controls.md):

- `NamedAsset` and `NamedAssetRegistry<T>`: assets referred to by name, persisted through
  `IAssetStorageService<T>`.
- `EditSession<T>`: a working copy with Apply and Discard, used by `PropertyPanel`, `SharedEditBar` and the
  edit tabs.
- `AssetWindow`: list and editor for any set of named assets.
- `SourceImages`, `BitmapCutoutCache`, `ITextureSource`: decoding and showing images. The host sets
  `TextureAnimationClock.PumpStarter`.

## Platform split

`Runtime/Platform` holds the interfaces the host implements (`IPrefsProvider`, `IFileDialog`,
`IDefaultsProvider`). `Editor/Platform` implements them with `EditorPrefs`, the file panels and Unity assets
(`MapAsset`, `MapAssetLoader`, `MapAssetWriter`) and stores named assets
(`EditorAssetStorageService`). A standalone host provides its own implementations of the
same interfaces and calls `UwedBootstrap`; it needs no other change to the core.

## Rules

- No `UnityEditor` outside `Editor/`; unfinished spots carry `TODO(platform-abstraction)`.
- UI elements are built once and updated through `Bind`/`Set`/`Clear`.
- UI Toolkit event phase: system-level input goes on the capture/trickle-down phase.
- Domain reload destroys `PreviewRenderUtility` and code-created materials; hook `AssemblyReloadEvents`.
- Layout in USS, not hard-coded pixels.

---

[Home](README.md) · [Concepts](Concepts.md) · **Architecture** · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)
