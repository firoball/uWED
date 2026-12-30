[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · **Textures** · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)

---

# Texture display and animation

![TextureSourceView, TextureCard and NameTextureSlot compared](images/control-textures.svg)

The three controls build on each other; take the smallest one that shows what you need.

| Control | Use it for | Example |
|---|---|---|
| `TextureSourceView` | the picture alone | a thumbnail in a list row |
| `TextureCard` | the picture with caption, name and info | the sprite of the selected type |
| `NameTextureSlot` | a card with an offset stepper | a wall side with its texture offset |

**Why not set `style.backgroundImage` yourself:** that works for one still image. The controls also keep the
aspect ratio, show "No preview" without an image, and follow an image that changes over time.

**Why `TextureAnimation` instead of an own timer:** all animations share one clock, which runs only while
something shows an animation. A view subscribes when it is attached and unsubscribes when it is detached. It
uses no `UnityEditor` call itself; the host provides the clock. The animation does not own its images: release
the textures you created.

`TextureDisplayBinding` gives the same behavior to an element you already have.

## Interfaces

| Type | Interface | Wiring |
|---|---|---|
| `ITextureSource` | `DisplayTexture`, `DisplayTextureChanged` | Implement it for any image that may change over time. |
| `TextureAnimation` | `SetFrames(frames, start)`, `IsWatched` | An `ITextureSource` that loops while something shows it. It does not own the images. No play-once, random timing or per-frame offsets. |
| `TextureFrame` | `TextureFrame(image, seconds)` | `seconds` is a `Func<float>`; without a positive value a frame lasts 0.25 s. |
| `TextureAnimationClock` | `PumpStarter` | The host sets it once. The uWED editor does this in `EditorBootstrap`; a standalone build has to do it too. |
| `TextureSourceView` | `Show(source)`, `SetImage(texture)`, `Size` | Shows “No preview” without an image. Unsubscribes when detached. |
| `TextureCard` | `Show`, `SetImage`, `Caption`, `TextureName`, `Info` | A `TextureSourceView` with three text lines. |
| `NameTextureSlot` | `OffsetStepper`, `Card`, `SetCaption`, `SetOffsetSectionVisible`, `SetTexture(Texture)` | Offset stepper above a card. `Texture` is uWED’s `Name`, `Width`, `Height`, `Value` class. |
| `TextureDisplayBinding` | `new(target, emptyMarker)`, `Show(source)` | Draws a source as the background of an element you already have. |

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;
using SlotTexture = uWED.Runtime.UI.Manipulator.Texture;

/// <summary>An animated preview, a card and a wall side slot for the same images.</summary>
public class TorchPreview : VisualElement
{
    public TorchPreview(IReadOnlyList<Texture2D> images)
    {
        var frames = new List<TextureFrame>();
        foreach (var image in images)
            frames.Add(new TextureFrame(image, () => 0.1f));

        var animation = new TextureAnimation();
        animation.SetFrames(frames);

        var view = new TextureSourceView(128f);
        view.Show(animation);
        Add(view);

        var card = new TextureCard { Caption = "Wall", TextureName = "TORCH" };
        card.Info = $"{images.Count} frames";
        card.Show(animation);
        Add(card);

        var slot = new NameTextureSlot();
        slot.SetCaption("Left side");
        slot.SetTexture(new SlotTexture
        {
            Name = "TORCH",
            Width = images[0].width,
            Height = images[0].height,
            Value = images[0],
        });
        slot.OffsetStepper.ValueChanged += offset => Debug.Log(offset);
        Add(slot);
    }
}
```

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · [Tutorial](Tutorial.md) · [Inspectors](Inspectors.md) · **[Controls](Controls.md)**\
Controls: [Overview](Controls.md) · [Values and dialogs](ControlsValuesAndDialogs.md) · **Textures** · [Bitmaps](ControlsBitmaps.md) · [Shared editing](ControlsEditing.md) · [Property panel](ControlsPropertyPanel.md) · [Assets](ControlsAssets.md)
