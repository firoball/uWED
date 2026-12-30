[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · **Extension points** · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Acknex extension points

`AcknexEditorBootstrap` (`Editor/Bootstrap`) registers these services with `ServiceLocator`. The mechanism
and each interface are documented in [uWED extension points](../../uWED/Docs/ExtensionPoints.md).

| Registered service | Implementation | Effect |
|---|---|---|
| `ISegmentManipulatorProvider` | `AcknexSegmentManipulatorProvider` | `WallManipulator` for every Segment |
| `IRegionManipulatorProvider` | `AcknexRegionManipulatorProvider` | `AcknexRegionManipulator` |
| `IMapObjectManipulatorProvider` | `AcknexMapObjectManipulatorProvider` | `AcknexMapObjectManipulator` (Thing and Actor) |
| `IWayManipulatorProvider` | `AcknexWayManipulatorProvider` | `AcknexWayManipulator` |
| `IManipulatorTypeProvider` | `AcknexManipulatorTypeProvider` | Type dropdown for map objects |
| `IAssetWindowProvider` | `AcknexTemplateWindowProvider` | Template window |
| `ITextureInfoProvider` | `AcknexTextureInfoProvider` | textures in the info panel, via name-matched Templates |
| `IDefaultNameProvider` | `AcknexDefaultNameProvider` | default names of unnamed items |
| `IItemColorProvider` | `AcknexItemColorProvider` | colors by object type |
| `IFileMenuExtension` | `AcknexFileMenuExtension` | script import entry |

Also registered: `TemplateRegistry<T>` and `TemplateResolver<T>` per template type, `AcknexAssetRegistries`
(with each asset registry), `IAssetStorageService`, `TextureFrameService`, `IScriptImportUI`.

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · **Extension points** · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
