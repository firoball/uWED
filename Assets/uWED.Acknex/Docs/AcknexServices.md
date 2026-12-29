# Acknex services and manipulators

`AcknexEditorBootstrap` (`Editor/Bootstrap`, `[InitializeOnLoad]`) registers uWED.Acknex with
`ServiceLocator`. The extension mechanism itself is documented in
[uWED extension points](../../uWED/Docs/ExtensionPoints.md); this page lists what Acknex plugs in.

| Registered service | Implementation | Effect |
|---|---|---|
| `ISegmentManipulatorProvider` | `AcknexSegmentManipulatorProvider` | `WallManipulator` for every Segment |
| `IRegionManipulatorProvider` | `AcknexRegionManipulatorProvider` | `AcknexRegionManipulator` |
| `IMapObjectManipulatorProvider` | `AcknexMapObjectManipulatorProvider` | `AcknexMapObjectManipulator` (Thing and Actor) |
| `IWayManipulatorProvider` | `AcknexWayManipulatorProvider` | `AcknexWayManipulator` |
| `IManipulatorTypeProvider` | `AcknexManipulatorTypeProvider` | Type dropdown for map objects |
| `ITemplateWindowProvider` | `AcknexTemplateWindowProvider` | Template window |
| `ITextureInfoProvider` | `AcknexTextureInfoProvider` | textures in the info panel, via name-matched Templates |
| `IDefaultNameProvider` | `AcknexDefaultNameProvider` | default names of unnamed items |
| `IItemColorProvider` | `AcknexItemColorProvider` | colors by object type |
| `IFileMenuExtension` | `AcknexFileMenuExtension` | script import entry |

Also registered: `TemplateRegistry<T>` and `TemplateResolver<T>` per template type, `AcknexAssetRegistries`
(with each asset registry), `IAssetStorageService`, `TextureFrameService`, `IScriptImportUI`.

## Template-driven manipulators

The Acknex Manipulators show the properties of the item's Template as tabs. `TemplateTabSet<T>` creates
one `TemplateTab` per `TemplatePropertyGroup` of a layout class (`WallTemplateLayout.Groups`, ...), binds
them to a `TemplateEditSession` and shows the usage text. `WallManipulator` is the reference
implementation: it resolves the Template of the Segment's name through `TemplateResolver<WallTemplate>`,
adds the tabs in its constructor through `TabView`, and edits the Template in a session that is applied
with the Manipulator's Apply.

To change which properties a tab shows, edit the layout class; see
[Template editor controls](TemplateEditorControls.md).
