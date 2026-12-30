# Progress

## Done

- Domain model, event bus, manipulator base, Vertex and Segment manipulators
- uWED.Acknex template and asset model with registries and batching
- WDL script import (WDL2CS) with result log and timings
- Template window: list rows with callback, stack, sides and animation icons; tabs per property group
- Bitmap pipeline: sheets, region selection, font layouts, Ovly resolution preview, palettes
- Textures: sides and cycles grid, per-side Mirror, side selector, Sky panorama, animated previews
- Acknex manipulators using template tabs; info panel badges and slot captions
- Generic controls moved into uWED: bitmap decoding and region editing, texture display and animation, edit sessions and tabs, named assets and asset window, property panel and grid
- Texture preview shows unsaved edits
- Controls reference in the developer docs, detailed for uWED.Acknex
- Consistent class naming in uWED.Acknex (templates versus assets)
- Template Inspectors show how often the open map uses a template
- Editor open and close events
- Developer docs for uWED and uWED.Acknex: concepts, diagrams, navigation
- Tutorial with sprite sample, including a custom Inspector
- Textured region floors in the map view: hovered floor, Design view with all floors, brightness slider

## In progress / open

- 3D editing mode
- Region floors: verify rotated textures against the engine; global script ambient; ceilings not shown yet
- Mesh preview is not fed by the Regions mode at present
- Hovering a region whose contour could not be triangulated is not handled
- Light and view settings are not saved
- Map and script name in the statistics panel are lost on reload
- Less boilerplate for Manipulators and Inspectors; shared Inspector code in uWED
- Generic templates in uWED; flexible map item types
- WDL map format on top of WMP
- Remaining `EditorPrefs` calls behind `Platform/` interfaces
- Grouped-by-file Bmap/Ovly list and per-sheet region overview
- Flic and Model texture previews; offsets in previews
- Truecolor images (decoding is 8-bit only)
- Creating assets from selected files, file picker

## Shelved

- Template rename with reference counting
- Texture usage tracking
- Scope-aware storage
- Instance-level skills, per-segment `Position`
- Typed accessors replacing reflection in the template editor
- Remembering view settings (grid, preview side) per asset
- Play once, random timing and frame offsets in the animation player
