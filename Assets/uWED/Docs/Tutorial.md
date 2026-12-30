[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · **Tutorial** · [Inspectors](Inspectors.md) · [Controls](Controls.md)

---

# Tutorial: an object Manipulator with a shared type

You extend the object Manipulator so that each object gets a **sprite type**: an image region with some
settings, shared by all objects of the same name.

![The three tabs of the finished Manipulator](images/tutorial-result.svg)

## The controls and why they are there

| Part of the window | Control | Why this one |
|---|---|---|
| Z, angle | `NumberStepperField`, `AngleDial` (from the base class) | values of this one object, saved with OK |
| choosing the type | `AssetReferenceField<SpriteType>` | searchable list that follows the registry |
| type settings | `PropertyPanel` | five fields from five property names |
| front direction | `AngleDial` inside the panel | a direction is easier to see than a number |
| image region | `BitmapRegionPanel` | drag the rectangle instead of typing four numbers |
| "Whole image" | `ConfirmOverlay` | it replaces a region the user has drawn |
| preview | `NameTextureSlot`, `TextureAnimation` | the base class already has the slot |
| Edit / Apply / Discard | `EditTab`, `EditTabSet`, `SharedEditBar` | a type change affects many objects |

## Try the finished sample

The code is in `Assets/uWED/Samples~/SpriteTutorial`. Unity ignores folders ending in `~`.

1. Copy the folder `SpriteTutorial` into `Assets/` with your file manager.
2. Choose *Window → uWED → Tutorial → Choose image folder* and select a folder with 8-bit PCX or LBM images.
   It is a folder picker, so the image files in it are greyed out.
3. Choose *Window → uWED → Tutorial → Use sprite Manipulator*.
4. Close and reopen the uWED window. Switch to Objects mode (O) and right-click an object.
5. Press *New* next to *Sprite type*. The new type is in edit mode.
6. On the *Type* tab, enter the image name with its extension in **File**, for example `guard.pcx`.
7. On the *Image* tab, drag a region, then press *Apply*.
8. Press *OK* to give the object this type.
9. Open the object again to change the type. It is read-only now: press *Edit* to change it for all objects
   that use it, or *Clone & Edit* to change a copy for this object only (then *Apply* and *OK*).

The registration lasts until the next script reload. With uWED.Acknex installed it replaces the Acknex object
Manipulator for that time. Remove the copied folder when you are done.

### Easy to miss

**Two things are saved separately:**

| You change | Saved with | Affects |
|---|---|---|
| the object: position, angle, which type it has | *OK* (or dropped with *Cancel*) | this object |
| the sprite type: file, region, frames | *Apply* (or dropped with *Discard*) | all objects with this type |

- *OK* does not apply type changes. Unapplied ones are lost without a question.
- *Cancel* does not undo *Apply*, and a type created with *New* stays.
- There are two angle dials. The one of the object is the angle stored in the map data. *FrontAngle* of the
  sprite type only shows how to replace a panel field with another control; nothing in the sample uses its value.
- The sample has no button to browse for an image. **File** is searched in the image folder and its
  subfolders; a full path works too.
- If no image appears, the line below the title on the *Image* tab tells why. PNG is not supported.
- *Frames* needs a region: the further frames are read to the right of it.
- In the Unity Editor, sprite types are assets in `Assets/Map/SpriteTutorial`. Select one to edit it in the
  Inspector with the same two tabs ([Step 5](#step-5-a-custom-inspector)). Unapplied changes are dropped when
  you select something else.

## Step 1: the shared data

```csharp
using UnityEngine;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;

/// <summary>
/// Look and settings shared by all map objects carrying its name: a region of an 8-bit image,
/// optionally followed by further animation frames to the right of it.
/// </summary>
public class SpriteType : NamedAsset, IBitmapRegion
{
    [SerializeField] string m_file = string.Empty;
    [SerializeField] int m_x;
    [SerializeField] int m_y;
    [SerializeField] int m_dx;
    [SerializeField] int m_dy;
    [SerializeField] int m_frames = 1;
    [SerializeField] float m_frameTime = 0.2f;
    [SerializeField] bool m_solid;
    [SerializeField] float m_frontAngle = 270f;

    [PropertyFile] public string File { get => m_file; set => m_file = value; }
    public int X { get => m_x; set => m_x = value; }
    public int Y { get => m_y; set => m_y = value; }
    public int Dx { get => m_dx; set => m_dx = value; }
    public int Dy { get => m_dy; set => m_dy = value; }
    public int Frames { get => m_frames; set => m_frames = Mathf.Max(1, value); }
    public float FrameTime { get => m_frameTime; set => m_frameTime = Mathf.Max(0f, value); }
    public bool Solid { get => m_solid; set => m_solid = value; }
    public float FrontAngle { get => m_frontAngle; set => m_frontAngle = Mathf.Repeat(value, 360f); }
}

/// <summary>The rectangle of one animation frame of a SpriteType.</summary>
public class SpriteFrame : IBitmapRegion
{
    readonly SpriteType m_type;
    readonly int m_index;

    public SpriteFrame(SpriteType type, int index)
    {
        m_type = type;
        m_index = index;
    }

    public string File => m_type.File;
    public int X => m_type.X + m_index * m_type.Dx;
    public int Y => m_type.Y;
    public int Dx => m_type.Dx;
    public int Dy => m_type.Dy;
}
```

- Deriving from `NamedAsset` lets a registry list, create, clone and save it.
- The object stores only the name (`MapObject.Name`), so the map format stays as it is.
- Implementing `IBitmapRegion` lets the bitmap classes cut the image without knowing about sprites.
- Setters keep values valid. The panel shows the corrected value after input.
- `SpriteFrame` describes the further animation frames, to the right of the first one.
- `SpriteType` needs a file of the same name, as every `ScriptableObject` does.

## Step 2: the tabs for the shared data

```csharp
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;

/// <summary>Fields of a SpriteType, with a dial for the front angle.</summary>
public class SpriteSettingsPanel : PropertyPanel
{
    static readonly PropertyGroup Group = new PropertyGroup("Type",
        new[] { "File", "Frames", "FrameTime", "Solid", "FrontAngle" });

    public SpriteSettingsPanel() : base(typeof(SpriteType), Group) { }

    protected override VisualElement BuildField(PropertyInfo info)
    {
        if (info.Name != nameof(SpriteType.FrontAngle))
            return base.BuildField(info);

        var dial = new AngleDial { Step = 45f };
        dial.ValueChanged += value => Write(info, value);
        AddRefresher(() => dial.Value = ReadValue<float>(info));
        return BuildLabeledRow(LabelOf(info), dial);
    }
}

/// <summary>Tab showing the property fields of a SpriteType.</summary>
public class SpriteSettingsTab : EditTab
{
    public SpriteSettingsPanel Panel => (SpriteSettingsPanel)Content;

    public SpriteSettingsTab() : base("Type", new SpriteSettingsPanel()) { }

    protected override void BindContent(IEditSession session) => Panel.Bind(session);
    public override void SetStep(float step) => Panel.SetStep(step);
    public override void Refresh() => Panel.Refresh();
}

/// <summary>Tab for marking the image region of a SpriteType.</summary>
public class SpriteImageTab : EditTab
{
    static readonly string[] RegionProperties = { "X", "Y", "Dx", "Dy" };

    readonly ConfirmOverlay m_confirm = new ConfirmOverlay();
    IEditSession m_session;
    Texture2D m_sheet;
    string m_sheetFile;

    BitmapRegionPanel Region => (BitmapRegionPanel)Content;

    /// <summary>Raised after the image files have been read again.</summary>
    public event Action Reloaded;

    public SpriteImageTab()
        : base("Image", new BitmapRegionPanel { PrefsKey = "uWED::Samples::SpriteTutorial::Region" })
    {
        Region.View.RegionChanged += SetRegion;
        Region.ReloadRequested += Reload;
        Region.AddToolbarItem(new Button(AskWholeImage) { text = "Whole image" });

        m_confirm.Block(Region.View);
        Region.Add(m_confirm);

        RegisterCallback<AttachToPanelEvent>(_ => Refresh());
        RegisterCallback<DetachFromPanelEvent>(_ => ReleaseSheet());
    }

    protected override void BindContent(IEditSession session)
    {
        if (m_session != null)
        {
            m_session.StateChanged -= Refresh;
            m_session.Edited -= Refresh;
        }

        m_session = session;
        if (m_session != null)
        {
            foreach (var name in RegionProperties)
                m_session.Track(typeof(SpriteType).GetProperty(name));
            m_session.StateChanged += Refresh;
            m_session.Edited += Refresh;
        }

        m_confirm.Close();
        Refresh();
    }

    public override void Refresh()
    {
        var type = m_session?.CurrentAsset as SpriteType;
        ShowSheet(type != null ? type.File : null);
        if (type != null)
            Region.View.SetRegion(type.X, type.Y, type.Dx, type.Dy);
        Region.View.SetEditable(m_session != null && m_session.IsEditing);
    }

    void SetRegion(RectInt region)
    {
        if (m_session == null || !m_session.IsEditing)
            return;

        var type = (SpriteType)m_session.CurrentAsset;
        m_session.NotifyEditing();
        type.X = region.x;
        type.Y = region.y;
        type.Dx = region.width;
        type.Dy = region.height;
        m_session.NotifyEdited();
    }

    void AskWholeImage() => m_confirm.Show("Use the whole image?", new[]
    {
        new ConfirmOption("Use whole image", () => SetRegion(new RectInt(0, 0, 0, 0))),
        new ConfirmOption("Cancel", null),
    });

    void ShowSheet(string file)
    {
        if (m_sheet != null && file == m_sheetFile)
            return;

        ReleaseSheet();
        m_sheetFile = file;
        Bar.Note = string.Empty;
        if (string.IsNullOrEmpty(file))
            return;

        var image = SourceImages.Get(file, out var reason);
        if (image == null)
        {
            Bar.Note = reason;
            return;
        }

        m_sheet = image.CreateTexture(image.Bounds);
        Region.View.SetTexture(m_sheet);
    }

    void ReleaseSheet()
    {
        if (m_sheet == null)
            return;

        Region.View.SetTexture(null);
        SourceImages.Release(m_sheet);
        m_sheet = null;
    }

    void Reload()
    {
        AssetFileResolver.Invalidate();
        SourceImages.Clear();
        ReleaseSheet();
        Refresh();
        Reloaded?.Invoke();
    }
}

/// <summary>The tabs editing one SpriteType through a shared edit session.</summary>
public class SpriteTabSet : EditTabSet, IDisposable
{
    readonly NamedAssetRegistry<SpriteType> m_registry;

    public SpriteSettingsTab Settings => (SpriteSettingsTab)EditTabs[0];
    public SpriteImageTab Image => (SpriteImageTab)EditTabs[1];

    /// <summary>The type as the tabs show it: the working copy while editing.</summary>
    public SpriteType Current => Session?.CurrentAsset as SpriteType;

    public SpriteTabSet(NamedAssetRegistry<SpriteType> registry)
        : base(new EditTab[] { new SpriteSettingsTab(), new SpriteImageTab() })
    {
        m_registry = registry;
        registry.AssetChanged += NotifyAssetChanged;
    }

    /// <summary>Binds the tabs to type (null unbinds). Pending edits of the previous type are dropped.</summary>
    public void Bind(SpriteType type, string title, float step)
    {
        var session = type != null ? new EditSession<SpriteType>(type, m_registry.MarkDirty) : null;
        BindSession(session, title, step);
    }

    /// <summary>Drops pending edits and stops listening to the registry.</summary>
    public void Dispose()
    {
        m_registry.AssetChanged -= NotifyAssetChanged;
        Discard();
    }
}
```

**`SpriteSettingsPanel`** lists property names; the panel picks a field for each C# type. `FrontAngle` is a
`float` that should not become a stepper, so `BuildField` is overridden for it. A field of your own needs two
lines: `Write` on input, `AddRefresher` to load it.

**`SpriteSettingsTab`** only connects the panel to the tab: bind, step size, reload.

**`SpriteImageTab`** shows what `PropertyPanel` does for you, done by hand:

1. `Track` the properties, otherwise *Apply* would not write them back.
2. Change `CurrentAsset`, the working copy, between `NotifyEditing` and `NotifyEdited`.
3. Reload on `StateChanged` (Edit, Apply, Discard) and `Edited`.

It also owns the texture of the whole image and releases it when the tab leaves the screen.

**`SpriteTabSet`** creates one `EditSession` per selected type and hands it to both tabs. A region drawn on one
tab and a frame count set on the other are applied or discarded together. `registry.MarkDirty` saves.

## Step 3: the Manipulator

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;

/// <summary>Object Manipulator that assigns a SpriteType by name and edits it in two further tabs.</summary>
public class SpriteObjectManipulator : MapObjectManipulator
{
    readonly NamedAssetRegistry<SpriteType> m_registry;
    readonly AssetReferenceField<SpriteType> m_picker;
    readonly SpriteTabSet m_tabs;
    readonly TextureAnimation m_animation = new TextureAnimation();
    readonly BitmapCutoutCache m_cutouts = new BitmapCutoutCache();
    readonly List<Texture2D> m_frameTextures = new List<Texture2D>();

    // Assigned while the base constructor runs, therefore neither readonly nor initialized here.
    VisualElement m_typeRow;
    NameTextureSlot m_slot;

    IReadOnlyDictionary<string, int> m_countByName;
    string m_pickedName;

    public SpriteObjectManipulator(VisualTreeAsset uxml, IManipulatorSettings settings,
        NamedAssetRegistry<SpriteType> registry)
        : base(uxml, settings)
    {
        m_registry = registry;

        m_picker = new AssetReferenceField<SpriteType>(registry);
        m_picker.style.flexGrow = 1;
        m_picker.ValueChanged += type => Assign(type);
        m_typeRow.Add(m_picker);
        m_typeRow.Add(new Button(CreateType) { text = "New" });

        m_tabs = new SpriteTabSet(registry);
        TabView.Add(m_tabs.Settings);
        TabView.Add(m_tabs.Image);
        m_tabs.Settings.Bar.AddStartAction("Clone & Edit", CloneAndEdit);
        m_tabs.Image.Bar.AddStartAction("Clone & Edit", CloneAndEdit);
        m_tabs.DirtyChanged += RefreshPreview;
        m_tabs.Changed += RefreshPreview;
        m_tabs.Image.Reloaded += RefreshPreview;

        foreach (var stepper in m_tabs.Settings.Panel.IntegerSteppers)
            stepper.AddToClassList(FixedStepStepperClass);

        RegisterCallback<AttachToPanelEvent>(_ => RefreshPreview());
        RegisterCallback<DetachFromPanelEvent>(_ => ReleaseFrames());
    }

    protected override void PopulateContent(VisualElement container)
    {
        base.PopulateContent(container);
        SetNameFieldVisible(false);

        var title = new Label("Sprite type");
        title.AddToClassList("manip-section-title");
        container.Add(title);

        m_typeRow = new VisualElement();
        m_typeRow.style.flexDirection = FlexDirection.Row;
        m_typeRow.style.alignItems = Align.FlexStart;
        container.Add(m_typeRow);
    }

    public override void SetCountByName(IReadOnlyDictionary<string, int> countByName)
    {
        m_countByName = countByName;
    }

    protected override void LoadTextureInfo(NameTextureSlot slot, MapObject copy)
    {
        m_slot = slot;
        slot.SetCaption("Sprite");
    }

    protected override void LoadValues(MapObject copy)
    {
        base.LoadValues(copy);

        m_pickedName = copy.Name ?? string.Empty;
        var type = m_registry.Get(m_pickedName);
        m_picker.SetValue(type);
        Bind(type);
    }

    protected override void WriteBack(MapObject target, MapObject editedCopy)
    {
        base.WriteBack(target, editedCopy);
        target.Name = m_pickedName;
    }

    void Assign(SpriteType type)
    {
        m_pickedName = type != null ? type.Name : string.Empty;
        Bind(type);
    }

    void Bind(SpriteType type)
    {
        m_tabs.Bind(type, type != null ? Title(type) : string.Empty, CurrentLinearStep);
    }

    string Title(SpriteType type)
    {
        int count = 0;
        m_countByName?.TryGetValue(type.Name, out count);
        if (OriginalTarget.Name != type.Name)
            count++;

        return $"{type.Name} · used by {count} object(s)";
    }

    void CreateType()
    {
        var type = m_registry.Create(m_registry.UniqueName("sprite"));
        m_picker.SetValue(type);
        Assign(type);
        m_tabs.BeginEdit();
    }

    void CloneAndEdit()
    {
        var source = m_registry.Get(m_pickedName);
        if (source == null)
            return;

        var clone = m_registry.Clone(source, null);
        m_picker.SetValue(clone);
        Assign(clone);
        m_tabs.BeginEdit();
    }

    void RefreshPreview()
    {
        if (m_slot == null)
            return;

        ReleaseFrames();
        var type = m_tabs.Current;
        var frames = new List<TextureFrame>();
        if (type != null)
        {
            int count = type.Dx > 0 ? type.Frames : 1;
            for (int i = 0; i < count; i++)
            {
                var texture = m_cutouts.Create(new SpriteFrame(type, i));
                if (texture == null)
                    break;

                m_frameTextures.Add(texture);
                frames.Add(new TextureFrame(texture, () => type.FrameTime));
            }
        }

        m_animation.SetFrames(frames);
        m_slot.Card.Show(m_animation);
        m_slot.TextureNameValue.text = type != null ? type.Name : "-";
        m_slot.ScaleValue.text = frames.Count > 0
            ? $"{m_frameTextures[0].width} x {m_frameTextures[0].height}, {frames.Count} frame(s)"
            : "No image";
    }

    void ReleaseFrames()
    {
        m_animation.SetFrames(null);
        foreach (var texture in m_frameTextures)
            SourceImages.Release(texture);
        m_frameTextures.Clear();
    }
}
```

When things happen:

| Moment | Call | What it does here |
|---|---|---|
| window is built, once | `PopulateContent` | reserves the row for the picker and hides the Name field |
| then | constructor | adds picker, tabs, buttons |
| right click on an object | `SetCountByName` | keeps the usage numbers for the bar title |
| then | `LoadTextureInfo` (from the base `LoadValues`) | remembers the preview slot |
| then | `LoadValues` | selects the object's type and binds a new session |
| any change to the type | `DirtyChanged`, `Changed` | rebuilds the preview from the working copy |
| OK | `WriteBack` | stores the type name in the object |

Details:

- `PopulateContent` runs before the constructor body, when `registry` is not stored yet. It only creates the
  empty row; `m_typeRow` is therefore not `readonly`.
- *Clone & Edit* is added with `AddStartAction`. It changes one object's type without touching the others.
- The window's *Step* box writes into every stepper. `FixedStepStepperClass` keeps the integer steppers at 1.
- `BitmapCutoutCache.Create` returns textures owned by the caller, so `ReleaseFrames` frees them.

## Step 4: register it

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Editor.Bootstrap;
using uWED.Editor.Platform;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Manipulator;

/// <summary>Menu entries activating the sprite Manipulator sample.</summary>
public static class SpriteTutorialSetup
{
    class Provider : IMapObjectManipulatorProvider
    {
        readonly NamedAssetRegistry<SpriteType> m_registry;

        public Provider(NamedAssetRegistry<SpriteType> registry) => m_registry = registry;

        public MapObjectManipulator Create(VisualTreeAsset uxml, IManipulatorSettings settings)
            => new SpriteObjectManipulator(uxml, settings, m_registry);
    }

    static NamedAssetRegistry<SpriteType> s_registry;

    /// <summary>The sprite types, shared by the Manipulator and the Inspector.</summary>
    public static NamedAssetRegistry<SpriteType> Registry
        => s_registry ??= new NamedAssetRegistry<SpriteType>(new EditorAssetStorageService("Assets/Map/SpriteTutorial"));

    [MenuItem("Window/uWED/Tutorial/Use sprite Manipulator")]
    static void Activate()
    {
        EditorBootstrap.EnsureInitialized();

        ServiceLocator.Register<IMapObjectManipulatorProvider>(new Provider(Registry));
        Debug.Log("Sprite Manipulator registered. Close and reopen the uWED window.");
    }

    [MenuItem("Window/uWED/Tutorial/Choose image folder")]
    static void ChooseImageFolder()
    {
        EditorBootstrap.EnsureInitialized();

        var folder = EditorUtility.OpenFolderPanel("Folder with the 8-bit images", AssetFileResolver.RootFolder, "");
        if (!string.IsNullOrEmpty(folder))
            AssetFileResolver.RootFolder = folder;
    }
}
```

`ManipulatorBinder` asks the provider once, when the window is built. That is why the window has to be
reopened. An extension would register from an `[InitializeOnLoad]` class instead, see
[Extension points](ExtensionPoints.md). The folder is named `Editor` because the storage uses `UnityEditor`;
the other files do not.

## Step 5: a custom Inspector

In the Unity Editor a sprite type is an asset, and Unity shows plain number fields for it. A custom Inspector
shows the Manipulator's tabs instead, with region picker, angle dial and *Edit*, *Apply*, *Discard*.
Save it as `Editor/SpriteTypeInspector.cs`:

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Editor.Bootstrap;

/// <summary>Unity Inspector of a SpriteType, built from the tabs of the sprite Manipulator.</summary>
[CustomEditor(typeof(SpriteType))]
public class SpriteTypeInspector : UnityEditor.Editor
{
    const float FloatStep = 0.1f;

    SpriteTabSet m_tabs;

    public override VisualElement CreateInspectorGUI()
    {
        EditorBootstrap.EnsureInitialized();

        var root = new VisualElement();
        // Row layout of the fields, which a Manipulator window brings along itself.
        var style = Resources.Load<StyleSheet>("ManipulatorBase");
        if (style != null)
            root.styleSheets.Add(style);

        m_tabs?.Dispose();
        m_tabs = new SpriteTabSet(SpriteTutorialSetup.Registry);

        var tabView = new TabView();
        tabView.AddToClassList("manip-tabview");
        tabView.Add(m_tabs.Settings);
        tabView.Add(m_tabs.Image);
        root.Add(tabView);

        var type = (SpriteType)target;
        m_tabs.Bind(type, type.Name, FloatStep);
        return root;
    }

    void OnDisable()
    {
        m_tabs?.Dispose();
        m_tabs = null;
    }
}
```

![The Manipulator and the Inspector both host the same tab set](images/shared-ui.svg)

It only hosts the tabs. It takes the registry from the setup class, so an *Apply* in the Inspector is also
seen by the Manipulator. The background is described in [Custom Inspectors](Inspectors.md).

## Next steps

- Ask before dropping changes: check `m_tabs.IsDirty` and show a `ConfirmOverlay`.
- Manage all types in one place with an [`AssetWindow`](ControlsAssets.md).
- Show the sprite in the info panel with `ITextureInfoProvider` ([Extension points](ExtensionPoints.md)).

---

[Home](README.md) · [Concepts](Concepts.md) · [Architecture](Architecture.md) · [Extension points](ExtensionPoints.md) · [Manipulators](Manipulators.md) · [Extending](ManipulatorExtension.md) · **Tutorial** · [Inspectors](Inspectors.md) · [Controls](Controls.md)
