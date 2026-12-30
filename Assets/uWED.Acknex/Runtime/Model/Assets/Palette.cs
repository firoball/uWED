using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Editing;

namespace uWED.Acknex.Runtime.Model.Assets
{
    /// <summary>
    /// Palette asset - AcknexCSApi models this as its own hierarchy (A3Object), not an Asset/Bitmap
    /// subtype, so it derives from TemplateAsset directly rather than ClassicAsset (no File field).
    /// </summary>
    public class Palette : TemplateAsset
    {
        [SerializeField] string m_palfile;
        [SerializeField] string m_anifile;
        [SerializeField] int m_cycle;
        [SerializeField] List<PaletteAnimation> m_anicolor = new List<PaletteAnimation>();
        [SerializeField] List<PaletteRange> m_range = new List<PaletteRange>();
        [SerializeField] uint m_flags;
        [SerializeField] bool m_active;

        /// <summary>True for the palette bitmaps use by default. Only one Palette is active at a time.</summary>
        public bool Active { get => m_active; set => m_active = value; }

        /// <summary>Palette source file.</summary>
        [PropertyFile]
        public string Palfile { get => m_palfile; set => m_palfile = value; }
        /// <summary>Graphics file whose colors the animation takes.</summary>
        [PropertyFile]
        public string Anifile { get => m_anifile; set => m_anifile = value; }
        /// <summary>Position of the palette in the palette animation; 0 leaves it out.</summary>
        public int Cycle { get => m_cycle; set => m_cycle = value; }

        /// <summary>Animated colors, at most PaletteAnimation.MaxCount.</summary>
        public List<PaletteAnimation> Anicolor { get => m_anicolor; set => m_anicolor = value ?? new List<PaletteAnimation>(); }

        /// <summary>Color ranges of the palette, each given by its first color index and its color count.</summary>
        public List<PaletteRange> Range { get => m_range; set => m_range = value ?? new List<PaletteRange>(); }

        /// <summary>Hard palette flag.</summary>
        public bool Hard
        {
            get => m_flags.IsSet(AcknexFlag.Hard);
            set => m_flags = value ? m_flags.Set(AcknexFlag.Hard) : m_flags.Reset(AcknexFlag.Hard);
        }

        /// <summary>Autorange palette flag.</summary>
        public bool Autorange
        {
            get => m_flags.IsSet(AcknexFlag.Autorange);
            set => m_flags = value ? m_flags.Set(AcknexFlag.Autorange) : m_flags.Reset(AcknexFlag.Autorange);
        }

        /// <summary>Blur palette flag.</summary>
        public bool Blur
        {
            get => m_flags.IsSet(AcknexFlag.Blur);
            set => m_flags = value ? m_flags.Set(AcknexFlag.Blur) : m_flags.Reset(AcknexFlag.Blur);
        }
    }
}
