using System.Collections.Generic;
using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Common base for every Template type whose Instance is placed map geometry (Wall/Thing/Actor/
    /// Region) - mirrors AcknexCSApi's MapObject&lt;T&gt;, which gives BaseObject/Region/Way eight
    /// generic Flag1..Flag8 slots identically, and the general-purpose Skill1..Skill8 values.
    ///
    /// m_flags is declared here, not in each subclass, because every flag a concrete Template exposes -
    /// Flag1..8 here plus whatever named flags BaseObjectTemplate/RegionTemplate add - packs into one
    /// physical uint32 per instance, mirroring how AcknexCSApi's real object holds them, rather than one
    /// field per base class in the hierarchy.
    /// </summary>
    public abstract class MapObjectTemplate : TemplateAsset
    {
        [SerializeField] protected uint m_flags;
        [SerializeField] float m_skill1;
        [SerializeField] float m_skill2;
        [SerializeField] float m_skill3;
        [SerializeField] float m_skill4;
        [SerializeField] float m_skill5;
        [SerializeField] float m_skill6;
        [SerializeField] float m_skill7;
        [SerializeField] float m_skill8;

        /// <summary>Names of the WDL function/label callback properties (If_*, Each_*) currently set on
        /// this Template and meaningful for its type - empty if none. Backs HasActionProperties and the
        /// action-indicator icon's tooltip.</summary>
        public abstract IReadOnlyList<string> PopulatedActionProperties { get; }

        /// <summary>True if at least one callback property is set (see PopulatedActionProperties) - drives
        /// the action-indicator icon on a Template picker's detail row.</summary>
        public bool HasActionProperties => PopulatedActionProperties.Count > 0;

        /// <summary>Returns the names of those entries whose value is not null/empty, in the given order.</summary>
        protected static List<string> CollectPopulated(params (string name, string value)[] properties)
        {
            var populated = new List<string>();
            foreach (var (name, value) in properties)
            {
                if (!string.IsNullOrEmpty(value))
                    populated.Add(name);
            }
            return populated;
        }

        /// <summary>General-purpose skill 1.</summary>
        public float Skill1 { get => m_skill1; set => m_skill1 = value; }
        /// <summary>General-purpose skill 2.</summary>
        public float Skill2 { get => m_skill2; set => m_skill2 = value; }
        /// <summary>General-purpose skill 3.</summary>
        public float Skill3 { get => m_skill3; set => m_skill3 = value; }
        /// <summary>General-purpose skill 4.</summary>
        public float Skill4 { get => m_skill4; set => m_skill4 = value; }
        /// <summary>General-purpose skill 5.</summary>
        public float Skill5 { get => m_skill5; set => m_skill5 = value; }
        /// <summary>General-purpose skill 6.</summary>
        public float Skill6 { get => m_skill6; set => m_skill6 = value; }
        /// <summary>General-purpose skill 7.</summary>
        public float Skill7 { get => m_skill7; set => m_skill7 = value; }
        /// <summary>General-purpose skill 8.</summary>
        public float Skill8 { get => m_skill8; set => m_skill8 = value; }

        /// <summary>Generic user-assignable flag slot 1, independent of every named flag on this type.</summary>
        public bool Flag1 { get => m_flags.IsSet(AcknexFlag.Flag1); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag1) : m_flags.Reset(AcknexFlag.Flag1); }
        /// <summary>Generic user-assignable flag slot 2, independent of every named flag on this type.</summary>
        public bool Flag2 { get => m_flags.IsSet(AcknexFlag.Flag2); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag2) : m_flags.Reset(AcknexFlag.Flag2); }
        /// <summary>Generic user-assignable flag slot 3, independent of every named flag on this type.</summary>
        public bool Flag3 { get => m_flags.IsSet(AcknexFlag.Flag3); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag3) : m_flags.Reset(AcknexFlag.Flag3); }
        /// <summary>Generic user-assignable flag slot 4, independent of every named flag on this type.</summary>
        public bool Flag4 { get => m_flags.IsSet(AcknexFlag.Flag4); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag4) : m_flags.Reset(AcknexFlag.Flag4); }
        /// <summary>Generic user-assignable flag slot 5, independent of every named flag on this type.</summary>
        public bool Flag5 { get => m_flags.IsSet(AcknexFlag.Flag5); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag5) : m_flags.Reset(AcknexFlag.Flag5); }
        /// <summary>Generic user-assignable flag slot 6, independent of every named flag on this type.</summary>
        public bool Flag6 { get => m_flags.IsSet(AcknexFlag.Flag6); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag6) : m_flags.Reset(AcknexFlag.Flag6); }
        /// <summary>Generic user-assignable flag slot 7, independent of every named flag on this type.</summary>
        public bool Flag7 { get => m_flags.IsSet(AcknexFlag.Flag7); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag7) : m_flags.Reset(AcknexFlag.Flag7); }
        /// <summary>Generic user-assignable flag slot 8, independent of every named flag on this type.</summary>
        public bool Flag8 { get => m_flags.IsSet(AcknexFlag.Flag8); set => m_flags = value ? m_flags.Set(AcknexFlag.Flag8) : m_flags.Reset(AcknexFlag.Flag8); }
    }
}
