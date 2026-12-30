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
