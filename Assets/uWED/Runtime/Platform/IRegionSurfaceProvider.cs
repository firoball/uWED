using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Textures;

namespace uWED.Runtime.Platform
{
    /// <summary>A textured side of a Region.</summary>
    public enum RegionSurface
    {
        Floor,
        Ceiling
    }

    /// <summary>How one surface of a Region is drawn.</summary>
    public struct RegionSurfaceParameters
    {
        /// <summary>The image of the surface; its current frame is drawn.</summary>
        public ITextureSource Texture;

        /// <summary>Texel column of a point (x, y) in map view coordinates:
        /// UvRowU.x * x + UvRowU.y * y + UvRowU.z.</summary>
        public Vector3 UvRowU;

        /// <summary>Texel row, counted from the top, computed like UvRowU.</summary>
        public Vector3 UvRowV;

        /// <summary>Factor on the image colors: 1 leaves them unchanged, 0 or less is black.</summary>
        public float Brightness;
    }

    /// <summary>Supplies the surfaces of Regions, registered by a format layer.</summary>
    public interface IRegionSurfaceProvider
    {
        /// <summary>Raised when TryGetSurface may return something else than before for the same input.</summary>
        event Action SurfacesChanged;

        /// <summary>Gets the parameters of surface of region; objects are the objects of the map.
        /// Returns false if the surface has no texture.</summary>
        bool TryGetSurface(Region region, RegionSurface surface, IReadOnlyList<MapObject> objects,
            out RegionSurfaceParameters parameters);
    }
}
