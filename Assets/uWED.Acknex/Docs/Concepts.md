[Home](README.md) · **Concepts** · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Templates and assets

**Templates and assets hold what a WDL script defines.** The map (WMP) file only holds the map items and
their names. The script defines what those names mean: walls, regions, things, actors, ways, textures and the
assets they use. *File > Load script...* reads these definitions into templates and assets; they can also be
created and edited in uWED.

![The WMP file delivers the map items, the WDL script the templates and assets, images are loaded from their source files](images/inputs.svg)

Script and map are loaded independently. A name in the map without a definition gets a blank template.
An asset keeps the name of its source file, which is resolved below `AssetFileResolver.RootFolder`; loading a
script sets this to the script's folder. Images and palettes are loaded from there. Sound, music, flic and
model files are not read yet.

A template is a shared type definition. A map item holds its geometry, a few base values such as its position, and a name.
What makes a wall a *brick wall* is stored once, in the template of that name. For plain uWED assets and map items, see
[Concepts](../../uWED/Docs/Concepts.md).

![A map item finds its template by name; templates reference each other and assets directly](images/templates.svg)

## Template and asset types

| Kind | Types | Linked from |
|---|---|---|
| Type template | `WallTemplate` (Segment), `RegionTemplate`, `WayTemplate`, `ThingTemplate`, `ActorTemplate` | map items, by name |
| Texture template | `TextureTemplate` | type templates |
| Asset | `Bmap`, `Ovly`, `Font`, `Flic`, `Model`, `Sound`, `Music`, `Palette` | templates |

`ThingTemplate` and `ActorTemplate` share the `MapObject` data type and are told apart by its `TypeId`, so a
name belongs to one of them only. The Player has no template. `WayTemplate` has no properties besides its name.

All of them derive from `AcknexAsset`. The class adds nothing to uWED's `NamedAsset`; it marks a type as
belonging to Acknex, so that the asset postprocessor, the copy menu entry and the reference fields leave other
named assets alone. The templates derive from `TemplateAsset`, the assets with a source file from `FileAsset`.

## From a name to a template

`TemplateResolver<T>` turns the name of an item into a template. The name is first made a legal WDL
identifier. An empty name stands for the default template of the type (`__default` plus the type, such as
`__defaultwall`).

| Method | If nothing matches | Used by |
|---|---|---|
| `Resolve(name)`, `ResolveAll(names)` | creates a template | Manipulators |
| `EnsureAll(names)` | creates a blank template marked `IsGenerated` | `AcknexTemplateSynchronizer` |
| `Find(name)` | returns `null` | read-only lookups that run often |

The synchronizer listens to map changes (load, add, edit), so every name used in the open map has a template.
`IsGenerated` is cleared when a template is saved; until then a script import overwrites it without asking.

## Editing

| Where | How edits are applied |
|---|---|
| Manipulator | template tabs behind *Edit*; applied with *Apply* or when the window is confirmed. *Clone & Edit* gives the item its own copy |
| Template window | editing starts on selection; the edit bar buttons of the tabs are hidden |
| Inspector | written directly, with Undo |

Because a template is shared, an edit changes every item with that name. The Template window only allows
renaming or deleting a type template that the open map does not use.

## Storage

The Editor creates templates below `Assets/Map/Templates` and assets below `Assets/Map/Assets`. Both roots are
set in `AcknexEditorBootstrap`.

---

[Home](README.md) · **Concepts** · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
