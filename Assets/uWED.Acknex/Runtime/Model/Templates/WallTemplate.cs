using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Acknex Wall properties, on top of the Wall/Thing/Actor-shared set on BaseObjectTemplate (see
    /// wall.md). Besides its own flags, a Wall has the texture offsets Offset_x and Offset_y, which are
    /// defaults: the offsets of a Segment using the Template override them. Position is the vertical
    /// position of specific wall types.
    /// </summary>
    public class WallTemplate : BaseObjectTemplate
    {
        [SerializeField] float m_offsetX;
        [SerializeField] float m_offsetY;
        [SerializeField] int m_position;

        /// <summary>Horizontal texture offset.</summary>
        public float Offset_x { get => m_offsetX; set => m_offsetX = value; }
        /// <summary>Vertical texture offset.</summary>
        public float Offset_y { get => m_offsetY; set => m_offsetY = value; }
        /// <summary>Vertical position of specific wall types.</summary>
        public int Position { get => m_position; set => m_position = value; }

        /// <summary>Transparent flag.</summary>
        public bool Transparent { get => m_flags.IsSet(AcknexFlag.Transparent); set => m_flags = value ? m_flags.Set(AcknexFlag.Transparent) : m_flags.Reset(AcknexFlag.Transparent); }
        /// <summary>Curtain flag.</summary>
        public bool Curtain { get => m_flags.IsSet(AcknexFlag.Curtain); set => m_flags = value ? m_flags.Set(AcknexFlag.Curtain) : m_flags.Reset(AcknexFlag.Curtain); }
        /// <summary>Portcullis flag.</summary>
        public bool Portcullis { get => m_flags.IsSet(AcknexFlag.Portcullis); set => m_flags = value ? m_flags.Set(AcknexFlag.Portcullis) : m_flags.Reset(AcknexFlag.Portcullis); }
        /// <summary>Fence flag.</summary>
        public bool Fence { get => m_flags.IsSet(AcknexFlag.Fence); set => m_flags = value ? m_flags.Set(AcknexFlag.Fence) : m_flags.Reset(AcknexFlag.Fence); }
    }
}
