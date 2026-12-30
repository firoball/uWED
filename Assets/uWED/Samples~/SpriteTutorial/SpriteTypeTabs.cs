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
