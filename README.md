# uWED

A level editor for a classic 2.5D game engine, built as a Unity Editor extension on Unity 6 LTS (6.3.1) with UI Toolkit (UXML/USS) — no IMGUI.

uWED started as a project to give the old Acknex3 engine a modern map editor. It's built generically enough that other formats can be added later rather than being locked to Acknex from the ground up — Acknex (WDL/WMP) is just the first one.

This README is for people working on the editor itself. A section for actual map-makers will get added once there's something worth documenting for them.

## What it does

You edit level geometry — vertices, segments, regions, ways, objects — through a set of panels and per-object "Manipulator" popups. 2D editing works; 3D is in progress.

Longer term the goal is to run standalone, outside the Unity Editor, mainly to support an Acknex (WDL/WMP) format extension. That's why there's a hard line between UnityEditor-only code and portable runtime code — see below.

## Requirements

Unity 6.3 LTS (or close enough). The third-party code in `Assets/ext/` consists of git submodules, so clone with
`git clone --recurse-submodules`.

## Layout

```
Runtime/   editor-independent code, has to stay UnityEditor-free — this includes Formats/
Editor/    UnityEditor-only code (Unity forces this to be top-level)
ext/       vendored third-party stuff, not part of uWED
```

Inside `Runtime/`:

- `Core/` — the domain model (`Vertex`, `Segment`, `Region`, `MapObject`, `Way`, all off `IndexedData`), editor modes/drawers, map I/O interfaces, geometry helpers
- `UI/` — the editor UI itself: the 2D view, the inspector, the Manipulator popups, the event bus, and the "Binder" classes that wire everything together, plus reusable editing and texture controls
- `Registry/`, `Editing/`, `Bitmaps/` — named assets, edit sessions and image decoding, shared by format extensions
- `Platform/` — interfaces like `IFileDialog`, `IPrefsProvider`, `IDefaultsProvider`, plus the `ServiceLocator`
- `Formats/` — map format loaders/writers (WMP for now). Was originally meant to be top-level, moved in here to get rid of an asmdef circular dependency
- `Bootstrap/` — builds and wires the UI, shared by the Editor and a later standalone build

`Editor/` has the UnityEditor-backed side of those `Platform/` interfaces (`EditorPrefsProvider`, `EditorFileDialog`, asset storage, ...), the asset inspector stuff, and `EditorEntryPoint`, which is the actual `EditorWindow` that ties it all together.

There's also a `uWED.Acknex/` folder living in-repo for now (own asmdefs already, not split into a separate package yet) — Acknex asset/template model, Manipulators, Inspectors and WDL script import, and later the WDL map format on top of WMP.

Full tree with current TODOs: [`uWED-FolderStructure.md`](uWED-FolderStructure.md).

## A few rules the codebase follows

- Anything touching `UnityEditor` lives under `Editor/`, full stop — no matter how editor-y something in `Runtime/` feels. Where that's not true yet, it's marked `TODO(platform-abstraction)`, not worked around.
- Only the bootstrap classes construct the UnityEditor-backed implementations and register them.
- New interfaces/events should look like the ones already there (`IPrefsProvider`, `BusEvent<T>`) rather than inventing a new shape.
- No half-way folder structures — an explicit TODO beats a "temporary" compromise that sticks around.
- UI Toolkit event phase matters: bubble-phase handlers on children can eat events before a parent-level handler sees them, so system-level input goes on the capture phase.
- Domain reload destroys `PreviewRenderUtility` instances and code-created materials, even though the C# objects survive — needs an `AssemblyReloadEvents` hook.
- Fix layout in USS (e.g. `height` vs `max-height`), not with hardcoded pixels in code.
- UI elements get built once in the constructor and updated via `Bind()`/`Set()`/`Clear()` afterwards — some of this runs on every mouse-move, so no rebuilding.
- The object-type Manipulators should all expose the same method shapes — no picking and choosing which methods a given one has.

## Where things stand

- Domain model, `EditorEventBus`, and the Manipulator window base are done.
- `VertexManipulator` is finished. `SegmentManipulator` works for what's confirmed so far.
- uWED.Acknex: WDL script import, asset and template registries, the Template window (Texture, Wall, Thing, Actor, Region, Way, assets and palettes), Inspectors with map highlight and usage count, bitmap/texture previews with animation and multiple sides, and Acknex manipulators using the template tabs.
- The Regions mode textures floors: the hovered one in the Construct view, all of them in the Design view.
- Still in progress: the 3D mode, the WDL map format, and moving the remaining `EditorPrefs` calls behind `Platform/` interfaces.
- Reusable controls (value fields, texture and bitmap views, property panel, asset window) are documented in the [controls reference](Assets/uWED/Docs/Controls.md).
- The reusable `ComboBoxField` control is a separate piece under `ext/GenericComboBoxField/`.

Details: [`PROGRESS.md`](PROGRESS.md), developer docs in [`Assets/uWED/Docs`](Assets/uWED/Docs/README.md) (concepts, architecture, tutorial, controls) and [`Assets/uWED.Acknex/Docs`](Assets/uWED.Acknex/Docs/README.md) (templates, assets, extending).

## Contributing

- Comments and any `.md` docs are in English, describe the code as it is (not how it got there), kept short.
- Target Unity 6.3 LTS.
- No `EditorPrefs`/UnityEditor calls outside `Editor/` — go through `Platform/`.

## License

CC BY-NC 4.0 — see [`LICENSE.md`](LICENSE.md).
