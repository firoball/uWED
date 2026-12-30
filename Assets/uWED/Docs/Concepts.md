[Home](README.md) · **Concepts** · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# Map items and assets

A level is made of **map items**. What many of them have in common is kept in **assets**, which the items
refer to by name.

![uWED map items refer to assets, which may refer to further assets; uWED.Acknex puts templates in between](images/concepts.svg)

| | Map item | Asset |
|---|---|---|
| What it is | a thing placed in the map | a distinct resource or set of shared data |
| Examples | vertex, segment, region, object, way | `SpriteType` of the [tutorial](Tutorial.md) |
| How many | any number, also with the same name | one per name |
| Own values | position, height, angle, offset | whatever the items of one name share |
| Stored in | the map (`MapDataSet`) | a file of its own |
| Changing it affects | this item | every item referring to it |
| Edited with | Manipulator, OK or Cancel | edit session, Apply or Discard |
| Defined by | uWED core | you, deriving from `NamedAsset` |

**"Map item" and `MapObject`.** *Map item* means any of the five classes deriving from `IndexedData`.
`MapObject` is only one of them: the point-like object placed in a region.

## Linking a map item to an asset

- The item stores only the **name** (`Name`), so the map format stays unchanged.
- Your code looks the asset up with `NamedAssetRegistry<T>.Get(name)`. It returns null if there is none.
- Many items may carry the same name and then share one asset.
- Vertices have no name.

The [tutorial](Tutorial.md) builds this link. The classes are described in
[Controls: assets](ControlsAssets.md) and [Shared editing](ControlsEditing.md).

## Nesting assets

An asset can refer to other assets, so you can build complex ones from basic ones.

```csharp
public class EnemyType : NamedAsset
{
    [SerializeField] float m_speed = 1f;
    [SerializeField] SpriteType m_sprite;   // basic asset
    [SerializeField] AlertSound m_sound;    // basic asset

    public float Speed { get => m_speed; set => m_speed = value; }
    public SpriteType Sprite { get => m_sprite; set => m_sprite = value; }
    public AlertSound Sound { get => m_sound; set => m_sound = value; }
}
```

A map item names only the `EnemyType`; the rest is reached through it.

- Assets refer to each other by object reference. Only map items link by name.
- A reference may be empty, so check for null.
- If a type can refer to itself, guard against loops when following the chain.
- To edit a reference, override `PropertyPanel.CreateReferenceField`, see
  [Property panel](ControlsPropertyPanel.md).

## Excursion: templates in uWED.Acknex

**Template** is a term of the Acknex extension, not of the uWED core. You meet it in the Acknex code, docs and
in its "Templates" toolbar menu. You do not need templates for your own extension.

A template describes what a map item is (`WallTemplate`, `RegionTemplate`, `ThingTemplate`) and refers to
other templates and assets. It adds a layer between item and asset:
segment → `WallTemplate` → `TextureTemplate` → `Bmap`.

- There is one template per name. Items with the same name share it.
- An empty name stands for the default template, and a blank template is created for a new name.
- Item values stay with the item. The offset in a `WallTemplate` is only the default for its segments.
- In code, Acknex templates and assets share the base class `TemplateAsset`, derived from `NamedAsset`.

Details: [Acknex architecture](../../uWED.Acknex/Docs/Architecture.md).

---

[Home](README.md) · **Concepts** · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · [Controls](Controls.md)
