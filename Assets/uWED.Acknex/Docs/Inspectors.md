[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · **Inspectors** · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)

---

# Acknex Inspectors

`AcknexInspector<T>` (`uWED.Acknex.Editor.AssetInspector`) is the base of all asset Inspectors. It shows one
titled `AcknexPropertyPanel` per group, writes edits directly to the asset with Undo, and
reports them to the registry. `TemplateInspector<T>` adds the map
highlight and the number of map items using the template, both only while the uWED
window is open. A subclass only names the layout:

```csharp
[CustomEditor(typeof(WallTemplate))]
public class WallTemplateInspector : TemplateInspector<WallTemplate>
{
    protected override IReadOnlyList<AcknexPropertyGroup> Groups => WallTemplateLayout.Groups;

    // Optional: offers "Highlight in Map" for the items using the template.
    protected override Type HighlightedDataType => typeof(Segment);
}
```

Override `MatchesTypeId` if several template types share the data type, as Thing and Actor do. Inspectors for
assets outside Acknex are covered in [uWED Inspectors](../../uWED/Docs/Inspectors.md).

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](Extending.md) · **Inspectors** · [Controls](Controls.md) · [uWED docs](../../uWED/Docs/README.md)
