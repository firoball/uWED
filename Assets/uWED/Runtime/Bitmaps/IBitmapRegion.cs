namespace uWED.Runtime.Bitmaps
{
    /// <summary>A rectangle of an image file.</summary>
    public interface IBitmapRegion
    {
        /// <summary>File reference of the image, as understood by BitmapSheets.Get.</summary>
        string File { get; }

        /// <summary>Left edge in pixels.</summary>
        int X { get; }

        /// <summary>Top edge in pixels.</summary>
        int Y { get; }

        /// <summary>Width in pixels, 0 or less for everything right of X.</summary>
        int Dx { get; }

        /// <summary>Height in pixels, 0 or less for everything below Y.</summary>
        int Dy { get; }
    }
}
