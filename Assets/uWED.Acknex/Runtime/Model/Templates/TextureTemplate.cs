using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Runtime.UI.Textures;
using uWED.Acknex.Runtime.Model.Assets;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Acknex Texture properties, following the reverse-engineered WDL property reference (the TEXTURE
    /// block keywords). The per-frame properties are lists whose lengths follow Sides (S) and Cycles (C):
    /// Bmaps and Offset_x/Offset_y hold S x C entries (one per Bmap), Mirror holds S, Delay and Scycles
    /// hold C. The list layout (entry index = side * Cycles + cycle) is the order in which a script lists
    /// them. Setting Sides or Cycles reshapes the lists (see SetShape). Far_dist, Far_color and Map_color are keywords of the block whose
    /// type and meaning are undocumented; they are held as plain integers. The image comes from Bmaps,
    /// Flic or Model, which the reference lists as alternatives; which one wins when several are set is
    /// not documented. Texture is edited in the
    /// Template window and Inspector; it has no Manipulator popup. The Template owns the animation of its
    /// image: DisplayTexture is the current frame and DisplayTextureChanged tells subscribers when it
    /// changes (see TextureAnimationClock); consumers only display it.
    /// </summary>
    public class TextureTemplate : TemplateAsset, ITextureSource
    {
        /// <summary>Animation ticks per second. Assumed: Delay values are counted in ticks of an engine
        /// running 16 ticks per second; the reference does not state the unit.</summary>
        public const float TicksPerSecond = 16f;
        /// <summary>Preview frame time used when Delay gives none, in seconds.</summary>
        public const float DefaultPreviewFrameSeconds = 0.25f;
        /// <summary>Frame of a newly created Template.</summary>
        public const int DefaultFrame = 1;
        /// <summary>Sides of a newly created Template.</summary>
        public const int DefaultSides = 1;
        /// <summary>Cycles of a newly created Template.</summary>
        public const int DefaultCycles = 1;
        /// <summary>Scale_x and Scale_y of a newly created Template (16 pixels per step).</summary>
        public const float DefaultScale = 16f;
        /// <summary>Svol of a newly created Template.</summary>
        public const float DefaultSvol = 0.5f;

        [SerializeField] int m_sides = DefaultSides;
        [SerializeField] int m_cycles = DefaultCycles;
        [SerializeField] int m_frame = DefaultFrame;
        [SerializeField] List<Bmap> m_bmaps = new() { null };
        [SerializeField] Flic m_flic;
        [SerializeField] string m_title;
        [SerializeField] Assets.Model m_model;
        [SerializeField] List<float> m_delay = new() { 0f };
        [SerializeField] List<bool> m_mirror = new() { false };
        [SerializeField] List<float> m_offsetX = new() { 0f };
        [SerializeField] List<float> m_offsetY = new() { 0f };
        [SerializeField] float m_random;
        [SerializeField] float m_scaleX = DefaultScale;
        [SerializeField] float m_scaleY = DefaultScale;
        [SerializeField] float m_ambient;
        [SerializeField] float m_albedo;
        [SerializeField] float m_radiance;
        [SerializeField] Sound m_sound;
        [SerializeField] float m_svol = DefaultSvol;
        [SerializeField] float m_sdist;
        [SerializeField] float m_svdist;
        [SerializeField] List<float> m_scycles = new() { 0f };
        [SerializeField] float m_scycle;
        [SerializeField] int m_farDist;
        [SerializeField] int m_farColor;
        [SerializeField] int m_mapColor;
        [SerializeField] TextureTemplate m_attach;
        [SerializeField] float m_posX;
        [SerializeField] float m_posY;
        [SerializeField] string m_touch;
        [SerializeField] Assets.Font m_font;
        [SerializeField] string m_ifTouch;
        [SerializeField] string m_ifRelease;
        [SerializeField] string m_ifKlick;
        [SerializeField] uint m_flags;
        [NonSerialized] readonly List<Texture2D> m_frames = new();
        [NonSerialized] int m_frameIndex;
        [NonSerialized] double m_nextFrameTime;
        [NonSerialized] Action m_displayTextureChanged;
        [NonSerialized] bool m_framesValid;

        /// <summary>Creates the frames of a Texture on demand, in playback order; null for none. The builder
        /// owns the images and replaces them each time it is called for the same Texture.</summary>
        public static Func<TextureTemplate, IList<Texture2D>> FrameBuilder;

        /// <summary>Number of sides (views) per cycle, at least 1. Setting it reshapes the lists (see SetShape).</summary>
        public int Sides { get => m_sides; set => SetShape(value, m_cycles); }
        /// <summary>Number of animation cycles, at least 1. Setting it reshapes the lists (see SetShape).</summary>
        public int Cycles { get => m_cycles; set => SetShape(m_sides, value); }
        /// <summary>Current/starting frame index.</summary>
        public int Frame { get => m_frame; set => m_frame = value; }
        /// <summary>One Bmap per side and cycle, Sides x Cycles entries.</summary>
        [TemplateGrid(nameof(Sides), nameof(Cycles))]
        public List<Bmap> Bmaps { get => m_bmaps; set => m_bmaps = value; }
        /// <summary>Flic animation this Texture plays, if any.</summary>
        public Flic Flic { get => m_flic; set => m_flic = value; }
        /// <summary>Display title.</summary>
        public string Title { get => m_title; set => m_title = value; }
        /// <summary>3D model this Texture represents, if any.</summary>
        public Assets.Model Model { get => m_model; set => m_model = value; }
        /// <summary>Delay per cycle, Cycles entries.</summary>
        [TemplateGrid(null, nameof(Cycles))]
        public List<float> Delay { get => m_delay; set => m_delay = value; }
        /// <summary>Horizontal-mirror flag per side, Sides entries.</summary>
        [TemplateGrid(nameof(Sides), null)]
        public List<bool> Mirror { get => m_mirror; set => m_mirror = value; }
        /// <summary>Horizontal offset per Bmap, Sides x Cycles entries.</summary>
        [TemplateGrid(nameof(Sides), nameof(Cycles))]
        public List<float> Offset_x { get => m_offsetX; set => m_offsetX = value; }
        /// <summary>Vertical offset per Bmap, Sides x Cycles entries.</summary>
        [TemplateGrid(nameof(Sides), nameof(Cycles))]
        public List<float> Offset_y { get => m_offsetY; set => m_offsetY = value; }
        /// <summary>Random animation-timing variance.</summary>
        public float Random { get => m_random; set => m_random = value; }
        /// <summary>Horizontal scale.</summary>
        public float Scale_x { get => m_scaleX; set => m_scaleX = value; }
        /// <summary>Vertical scale.</summary>
        public float Scale_y { get => m_scaleY; set => m_scaleY = value; }
        /// <summary>Ambient light contribution.</summary>
        public float Ambient { get => m_ambient; set => m_ambient = value; }
        /// <summary>Surface albedo.</summary>
        public float Albedo { get => m_albedo; set => m_albedo = value; }
        /// <summary>Emitted light radiance.</summary>
        public float Radiance { get => m_radiance; set => m_radiance = value; }
        /// <summary>Sound played by this Texture, if any.</summary>
        public Sound Sound { get => m_sound; set => m_sound = value; }
        /// <summary>Sound volume.</summary>
        public float Svol { get => m_svol; set => m_svol = value; }
        /// <summary>Sound falloff distance.</summary>
        public float Sdist { get => m_sdist; set => m_sdist = value; }
        /// <summary>Sound variable/randomized distance.</summary>
        public float Svdist { get => m_svdist; set => m_svdist = value; }
        /// <summary>Sound-cycle timing per cycle, Cycles entries.</summary>
        [TemplateGrid(null, nameof(Cycles))]
        public List<float> Scycles { get => m_scycles; set => m_scycles = value; }
        /// <summary>Single sound-cycle timing value. Assumed to be Scycles[0]; not documented. Not shown in the editor.</summary>
        public float Scycle { get => m_scycle; set => m_scycle = value; }
        /// <summary>Another Texture this one attaches to. Self-referential - a resolver walking this chain needs a cycle guard.</summary>
        public TextureTemplate Attach { get => m_attach; set => m_attach = value; }
        /// <summary>Far-distance value. Keyword of the WDL TEXTURE block; type and meaning are undocumented.</summary>
        public int Far_dist { get => m_farDist; set => m_farDist = value; }
        /// <summary>Far color value. Keyword of the WDL TEXTURE block; type and meaning are undocumented.</summary>
        public int Far_color { get => m_farColor; set => m_farColor = value; }
        /// <summary>Map color value. Keyword of the WDL TEXTURE block; type and meaning are undocumented.</summary>
        public int Map_color { get => m_mapColor; set => m_mapColor = value; }
        /// <summary>Horizontal position.</summary>
        public float Pos_x { get => m_posX; set => m_posX = value; }
        /// <summary>Vertical position.</summary>
        public float Pos_y { get => m_posY; set => m_posY = value; }
        /// <summary>Touch interaction label.</summary>
        public string Touch { get => m_touch; set => m_touch = value; }
        /// <summary>Font this Texture renders with, if any.</summary>
        public Assets.Font Font { get => m_font; set => m_font = value; }
        /// <summary>WDL function/label name invoked on touch.</summary>
        public string If_touch { get => m_ifTouch; set => m_ifTouch = value; }
        /// <summary>WDL function/label name invoked on release.</summary>
        public string If_release { get => m_ifRelease; set => m_ifRelease = value; }
        /// <summary>WDL function/label name invoked on klick.</summary>
        public string If_klick { get => m_ifKlick; set => m_ifKlick = value; }

        // TODO: re-check frame selection (Frame, Sides, Cycles), the Delay unit and per-cycle Delay against
        // the engine.

        /// <inheritdoc/>
        public Texture2D DisplayTexture
        {
            get
            {
                EnsureFrames();
                return m_frameIndex >= 0 && m_frameIndex < m_frames.Count ? m_frames[m_frameIndex] : null;
            }
        }

        /// <summary>Discards the frames so that FrameBuilder creates them again when next needed. Subscribers
        /// of DisplayTextureChanged are told right away.</summary>
        public void InvalidateFrames()
        {
            m_framesValid = false;
            if (m_displayTextureChanged == null)
                return;

            EnsureFrames();
            m_displayTextureChanged.Invoke();
        }

        void EnsureFrames()
        {
            if (m_framesValid)
                return;

            m_framesValid = true;
            m_frames.Clear();
            var frames = FrameBuilder?.Invoke(this);
            if (frames != null)
                m_frames.AddRange(frames);

            m_frameIndex = m_frames.Count == 0 ? -1 : Mathf.Clamp(m_frame - 1, 0, m_frames.Count - 1);
            m_nextFrameTime = 0d;
        }

        /// <inheritdoc/>
        public event Action DisplayTextureChanged
        {
            add
            {
                m_displayTextureChanged += value;
                TextureAnimationClock.Register(this);
            }
            remove
            {
                m_displayTextureChanged -= value;
                if (m_displayTextureChanged == null)
                    TextureAnimationClock.Unregister(this);
            }
        }

        internal float FrameSeconds
            => m_delay != null && m_delay.Count > 0 && m_delay[0] > 0f ? m_delay[0] / TicksPerSecond : DefaultPreviewFrameSeconds;

        /// <summary>Replaces the frames of the image, in playback order, and starts at the frame selected by
        /// Frame. The frames are a cache of the current bitmap state, not saved with the Template, and not
        /// copied by cloning or by an edit session's working copy.</summary>
        public void SetFrames(IEnumerable<Texture2D> frames)
        {
            m_framesValid = true;
            m_frames.Clear();
            if (frames != null)
                m_frames.AddRange(frames);

            m_frameIndex = m_frames.Count == 0 ? -1 : Mathf.Clamp(m_frame - 1, 0, m_frames.Count - 1);
            m_nextFrameTime = 0d;
            m_displayTextureChanged?.Invoke();
        }

        /// <summary>Moves to the next frame if its time has come. Called by TextureAnimationClock.</summary>
        internal void Advance(double now)
        {
            EnsureFrames();
            if (m_frames.Count < 2)
                return;

            if (m_nextFrameTime <= 0d)
            {
                m_nextFrameTime = now + FrameSeconds;
                return;
            }

            if (now < m_nextFrameTime)
                return;

            m_frameIndex = (m_frameIndex + 1) % m_frames.Count;
            m_nextFrameTime = now + FrameSeconds;
            m_displayTextureChanged?.Invoke();
        }

        void OnEnable() => EnsureShape();

        /// <summary>Sets Sides and Cycles (each at least 1) and reshapes the lists to match, keeping every
        /// entry at its (side, cycle) position and filling new entries with defaults.</summary>
        public void SetShape(int sides, int cycles)
        {
            sides = Mathf.Max(1, sides);
            cycles = Mathf.Max(1, cycles);

            m_bmaps = Reshape(m_bmaps, m_sides, m_cycles, sides, cycles);
            m_offsetX = Reshape(m_offsetX, m_sides, m_cycles, sides, cycles);
            m_offsetY = Reshape(m_offsetY, m_sides, m_cycles, sides, cycles);
            m_mirror = Resize(m_mirror, sides);
            m_delay = Resize(m_delay, cycles);
            m_scycles = Resize(m_scycles, cycles);
            m_sides = sides;
            m_cycles = cycles;
        }

        /// <summary>Restores the list lengths demanded by the current Sides and Cycles, e.g. after loading
        /// an asset saved with other lengths.</summary>
        public void EnsureShape() => SetShape(m_sides, m_cycles);

        static List<TItem> Reshape<TItem>(List<TItem> source, int oldSides, int oldCycles, int sides, int cycles)
        {
            var result = new List<TItem>(sides * cycles);
            for (int side = 0; side < sides; side++)
            {
                for (int cycle = 0; cycle < cycles; cycle++)
                {
                    int oldIndex = side * oldCycles + cycle;
                    bool existed = source != null && side < oldSides && cycle < oldCycles && oldIndex < source.Count;
                    result.Add(existed ? source[oldIndex] : default);
                }
            }
            return result;
        }

        static List<TItem> Resize<TItem>(List<TItem> source, int count)
        {
            var result = new List<TItem>(count);
            for (int i = 0; i < count; i++)
                result.Add(source != null && i < source.Count ? source[i] : default);
            return result;
        }

        /// <summary>Oneshot flag.</summary>
        public bool Oneshot { get => m_flags.IsSet(AcknexFlag.Oneshot); set => m_flags = value ? m_flags.Set(AcknexFlag.Oneshot) : m_flags.Reset(AcknexFlag.Oneshot); }
        /// <summary>Floor flag. Known only as a WDL texture flag keyword; its meaning is undocumented.</summary>
        public bool Floor { get => m_flags.IsSet(AcknexFlag.Floor); set => m_flags = value ? m_flags.Set(AcknexFlag.Floor) : m_flags.Reset(AcknexFlag.Floor); }
        /// <summary>Svis flag. Known only as a WDL texture flag keyword; its meaning is undocumented.</summary>
        public bool Svis { get => m_flags.IsSet(AcknexFlag.Svis); set => m_flags = value ? m_flags.Set(AcknexFlag.Svis) : m_flags.Reset(AcknexFlag.Svis); }
        /// <summary>Walking flag. Known only as a WDL texture flag keyword; its meaning is undocumented.</summary>
        public bool Walking { get => m_flags.IsSet(AcknexFlag.Walking); set => m_flags = value ? m_flags.Set(AcknexFlag.Walking) : m_flags.Reset(AcknexFlag.Walking); }
        /// <summary>Standby flag. Known only as a WDL texture flag keyword; its meaning is undocumented.</summary>
        public bool Standby { get => m_flags.IsSet(AcknexFlag.Standby); set => m_flags = value ? m_flags.Set(AcknexFlag.Standby) : m_flags.Reset(AcknexFlag.Standby); }
        /// <summary>Reflect flag.</summary>
        public bool Reflect { get => m_flags.IsSet(AcknexFlag.Reflect); set => m_flags = value ? m_flags.Set(AcknexFlag.Reflect) : m_flags.Reset(AcknexFlag.Reflect); }
        /// <summary>Rope flag. Known only as a WDL texture flag keyword; its meaning is undocumented.</summary>
        public bool Rope { get => m_flags.IsSet(AcknexFlag.Rope); set => m_flags = value ? m_flags.Set(AcknexFlag.Rope) : m_flags.Reset(AcknexFlag.Rope); }

        /// <summary>Ghost flag.</summary>
        public bool Ghost { get => m_flags.IsSet(AcknexFlag.Ghost); set => m_flags = value ? m_flags.Set(AcknexFlag.Ghost) : m_flags.Reset(AcknexFlag.Ghost); }
        /// <summary>Diaphanous flag.</summary>
        public bool Diaphanous { get => m_flags.IsSet(AcknexFlag.Diaphanous); set => m_flags = value ? m_flags.Set(AcknexFlag.Diaphanous) : m_flags.Reset(AcknexFlag.Diaphanous); }
        /// <summary>Behind flag.</summary>
        public bool Behind { get => m_flags.IsSet(AcknexFlag.Behind); set => m_flags = value ? m_flags.Set(AcknexFlag.Behind) : m_flags.Reset(AcknexFlag.Behind); }
        /// <summary>Shadow flag.</summary>
        public bool Shadow { get => m_flags.IsSet(AcknexFlag.Shadow); set => m_flags = value ? m_flags.Set(AcknexFlag.Shadow) : m_flags.Reset(AcknexFlag.Shadow); }
        /// <summary>Lightmap flag.</summary>
        public bool Lightmap { get => m_flags.IsSet(AcknexFlag.Lightmap); set => m_flags = value ? m_flags.Set(AcknexFlag.Lightmap) : m_flags.Reset(AcknexFlag.Lightmap); }
        /// <summary>Sky flag.</summary>
        public bool Sky { get => m_flags.IsSet(AcknexFlag.Sky); set => m_flags = value ? m_flags.Set(AcknexFlag.Sky) : m_flags.Reset(AcknexFlag.Sky); }
        /// <summary>Wire flag.</summary>
        public bool Wire { get => m_flags.IsSet(AcknexFlag.Wire); set => m_flags = value ? m_flags.Set(AcknexFlag.Wire) : m_flags.Reset(AcknexFlag.Wire); }
        /// <summary>Cluster flag.</summary>
        public bool Cluster { get => m_flags.IsSet(AcknexFlag.Cluster); set => m_flags = value ? m_flags.Set(AcknexFlag.Cluster) : m_flags.Reset(AcknexFlag.Cluster); }
        /// <summary>No_clip flag.</summary>
        public bool No_clip { get => m_flags.IsSet(AcknexFlag.No_clip); set => m_flags = value ? m_flags.Set(AcknexFlag.No_clip) : m_flags.Reset(AcknexFlag.No_clip); }
        /// <summary>Clip flag.</summary>
        public bool Clip { get => m_flags.IsSet(AcknexFlag.Clip); set => m_flags = value ? m_flags.Set(AcknexFlag.Clip) : m_flags.Reset(AcknexFlag.Clip); }
        /// <summary>Sloop flag.</summary>
        public bool Sloop { get => m_flags.IsSet(AcknexFlag.Sloop); set => m_flags = value ? m_flags.Set(AcknexFlag.Sloop) : m_flags.Reset(AcknexFlag.Sloop); }
        /// <summary>Condensed flag.</summary>
        public bool Condensed { get => m_flags.IsSet(AcknexFlag.Condensed); set => m_flags = value ? m_flags.Set(AcknexFlag.Condensed) : m_flags.Reset(AcknexFlag.Condensed); }
        /// <summary>Narrow flag.</summary>
        public bool Narrow { get => m_flags.IsSet(AcknexFlag.Narrow); set => m_flags = value ? m_flags.Set(AcknexFlag.Narrow) : m_flags.Reset(AcknexFlag.Narrow); }
        /// <summary>Save flag.</summary>
        public bool Save { get => m_flags.IsSet(AcknexFlag.Save); set => m_flags = value ? m_flags.Set(AcknexFlag.Save) : m_flags.Reset(AcknexFlag.Save); }
    }
}
