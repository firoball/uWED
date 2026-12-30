[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · **Manipulators** · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Template-driven Manipulators

The template tabs show the WDL definition behind a map item's name: the template holds the data of the item
and, through its texture properties, its textures, as read from the WDL script or edited in uWED. See
[Concepts](Concepts.md).

The Acknex Manipulators show the properties of the item's Template as tabs. `AcknexTabSet<T>` creates
one `AcknexTab` per `AcknexPropertyGroup` of a layout class (`WallTemplateLayout.Groups`, ...), binds
them to an `EditSession<AcknexAsset>` and shows the usage text. `WallManipulator` is the reference
implementation: it resolves the Template of the Segment's name through `TemplateResolver<WallTemplate>`,
adds the tabs in its constructor through `TabView`, and edits the Template in a session that is applied
with the Manipulator's Apply. The region and map object Manipulators work the same way; the map object
Manipulator switches between Thing and Actor tabs with the selected type. `AcknexWayManipulator` has a
template picker without tabs.

In addition, the bootstrap creates an `AcknexTemplateSynchronizer`, which keeps a template present for every
name in the open map; see [Concepts](Concepts.md#from-a-name-to-a-template).

To change which properties a tab shows, edit the layout class; see
[Controls](Controls.md).

The base classes and their lifecycle are described in [uWED Manipulators](../../uWED/Docs/Manipulators.md).

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · **Manipulators** · [Extending](Extending.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
