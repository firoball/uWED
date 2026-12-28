using System;

namespace uWED.Acknex.Runtime.Model.Assets
{
    /// <summary>A run of palette colors: the index of its first color and how many colors it spans.</summary>
    [Serializable]
    public struct PaletteRange
    {
        /// <summary>Index of the first color of the range.</summary>
        public int Index;
        /// <summary>Number of colors in the range.</summary>
        public int Count;

        /// <summary>Creates a range of count colors starting at index.</summary>
        public PaletteRange(int index, int count)
        {
            Index = index;
            Count = count;
        }
    }
}
