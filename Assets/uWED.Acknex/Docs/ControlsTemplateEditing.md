[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · **Template editing** · [Bitmaps and textures](ControlsBitmaps.md) · [Palettes](ControlsPalettes.md)

---

# Template editing

![A layout names properties; the panel builds the fields for tabs, Template window and Inspector](images/control-templateediting.svg)

**Use `AcknexPropertyPanel`** to show the properties of a template or asset. It is uWED's
[`PropertyPanel`](../../uWED/Docs/ControlsPropertyPanel.md) with fields for Acknex types added: references to
other templates and assets, actor targets, palette sources, ranges and animations, and texture previews.

**Why not build the fields yourself:** you would have to load each value, write it to a working copy, reload it
after Discard and repeat this for tabs, window and Inspector.

## Step by step: a new property on a template

1. Add a public read/write property with a serialized field to the template class.

   ```csharp
   [SerializeField] float m_glow;
   public float Glow { get => m_glow; set => m_glow = value; }
   ```

2. Add its name to a group of the layout, here `WallTemplateLayout`:

   ```csharp
   new AcknexPropertyGroup("Properties", new[] { "Map_color", "Dist", "Glow" }),
   ```

3. Compile. The field appears in the Segment window tab, the Template window and the Inspector. A `float` gets a
   stepper, a `bool` a toggle, a template or asset type a picker.
4. To read it from a WDL script, add a mapping in `AcknexPropertyMaps`.

A property type that has no field needs a case in `AcknexPropertyPanel.BuildField`. The tabs create the panel
themselves, so a subclass of your own is not picked up by them.

## Interfaces

| Member | Purpose |
|---|---|
| `new AcknexPropertyPanel(assetType, group)` | Fields of one group |
| `Bind(session)` | Shows and edits an `EditSession<AcknexAsset>`; `null` unbinds |
| `Refresh()`, `SetStep(step)`, `IntegerSteppers` | Inherited from `PropertyPanel` |
| `AcknexPropertyGroup` | `PropertyGroup` plus `showPreview`, `previewRows`, `showBitmap`, `showPalette` |
| `new AcknexTab(assetType, group)` | A tab with Edit, Apply, Discard and Clone & Edit around a panel |
| `AcknexTab.CloneRequested` | Raised by Clone & Edit; the host creates the copy |

Create the session as `EditSession<AcknexAsset>`, not as a session of the derived type: the panel and its
palette and bitmap fields expect exactly this type.

Ready-made layouts: `WallTemplateLayout`, `RegionTemplateLayout`, `ThingTemplateLayout`, `ActorTemplateLayout`,
`TextureTemplateLayout` (each with `Groups`), `SkillTemplateLayout.Group` and `MediaLayouts`.

## Sample: all wall template fields in an own window

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;

/// <summary>Edit bar above every property group of one wall template.</summary>
public class WallForm : ScrollView
{
    public WallForm(WallTemplate wall, NamedAssetRegistry<WallTemplate> walls)
    {
        styleSheets.Add(Resources.Load<StyleSheet>("ManipulatorBase"));
        AcknexManipulatorStyles.ApplyTo(this);

        var session = new EditSession<AcknexAsset>(wall, asset => walls.MarkDirty((WallTemplate)asset));

        var bar = new SharedEditBar();
        bar.Bind(session, wall.Name);
        Add(bar);

        foreach (var group in WallTemplateLayout.Groups)
        {
            var panel = new AcknexPropertyPanel(typeof(WallTemplate), group);
            panel.Bind(session);
            Add(panel);
        }
    }
}
```

Get the registry with `ServiceLocator.TryGet<NamedAssetRegistry<WallTemplate>>`.

## Sample: one template tab

```csharp
var tab = new AcknexTab(typeof(WallTemplate), WallTemplateLayout.Groups[0]);
var session = new EditSession<AcknexAsset>(wall, asset => walls.MarkDirty((WallTemplate)asset));
tab.Bind(session, wall.Name);
tab.CloneRequested += () => Debug.Log("copy the template here");

var tabs = new TabView();
tabs.Add(tab);
```

Inside the assembly, `AcknexTabSet<T>` builds one tab per group and binds them to one session
(`Bind(template, openName, countByName, step)`); `WallManipulator` shows the wiring.

## Internal fields

| Control | Used for | Interface |
|---|---|---|
| `AcknexReferenceField<T>` | `Texture`, `Below`, `Bmaps` and other references | `Value`, `SetValue`, `SetExcluded`, `ValueChanged` |
| `ActorTargetField` | `Target` of an actor: a fixed mode, or a way, wall, thing or actor | `SetValue(ActorTargetRef)`, `ValueChanged` |
| `TemplateGridField` | Lists with `[PropertyGrid]`; bitmap lists get thumbnails and a mirror toggle per side | `Rebuild`, `Refresh` |

A list becomes a grid through `[PropertyGrid(rows, columns)]`, which names the two int properties giving its
size:

```csharp
[PropertyGrid(nameof(Sides), nameof(Cycles))]   // rows: Sides, columns: Cycles
public List<Bmap> Bmaps { get; set; }

[PropertyGrid(null, nameof(Cycles))]            // one row of Cycles columns
public List<float> Delay { get; set; }
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)** · [uWED docs](../../uWED/Docs/README.md)\
Controls: [Overview](Controls.md) · **Template editing** · [Bitmaps and textures](ControlsBitmaps.md) · [Palettes](ControlsPalettes.md)
