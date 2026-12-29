using System;

namespace uWED.Acknex.Runtime.Model.Assets
{
    /// <summary>One animated color of a palette: colors of the animation palette replace a color of the
    /// base palette one after another.</summary>
    [Serializable]
    public struct PaletteAnimation
    {
        /// <summary>Largest number of animated colors a palette may have.</summary>
        public const int MaxCount = 32;

        /// <summary>Index of the animated color in the base palette.</summary>
        public int Color;
        /// <summary>Index of the first color in the animation palette.</summary>
        public int Start;
        /// <summary>Number of colors in the animation area.</summary>
        public int Length;
        /// <summary>Time in ticks between two color changes.</summary>
        public int Delay;

        public PaletteAnimation(int color, int start, int length, int delay)
        {
            Color = color;
            Start = start;
            Length = length;
            Delay = delay;
        }
    }
}
