using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>
    /// Floor and ceiling of a Region as the Acknex engine textures them, from the Region Template and its
    /// Floor_tex or Ceil_tex. For a map point (x, y), the rotation centre (gx, gy) and the angle a in
    /// radians: dx = x - gx, dy = y - gy, px = dx cos a + dy sin a + gx, py = -dx sin a + dy cos a + gy,
    /// U = -(Scale_x px + offs_x), V = Scale_y py + offs_y, with U and V in texels, V counted from the top
    /// of the image. The centre is the first placed object of the Genius Template, or (0, 0).
    /// </summary>
    public sealed class AcknexRegionSurfaceProvider : IRegionSurfaceProvider
    {
        // TODO(map-scale): matches the default scale of MapWmpLoader.
        const float ViewUnitsPerMapUnit = 8f;

        readonly TemplateResolver<RegionTemplate> m_regions;
        readonly TemplateResolver<ThingTemplate> m_things;
        readonly TemplateResolver<ActorTemplate> m_actors;

        /// <inheritdoc/>
        public event Action SurfacesChanged;

        /// <summary>Looks up Region Templates and the Genius objects with these resolvers. A change in one of
        /// the sources raises SurfacesChanged.</summary>
        public AcknexRegionSurfaceProvider(TemplateResolver<RegionTemplate> regions,
            TemplateResolver<ThingTemplate> things, TemplateResolver<ActorTemplate> actors,
            params INamedAssetRegistry[] sources)
        {
            m_regions = regions;
            m_things = things;
            m_actors = actors;

            foreach (INamedAssetRegistry source in sources)
            {
                source.AssetChanged += _ => SurfacesChanged?.Invoke();
                source.ListChanged += () => SurfacesChanged?.Invoke();
            }
        }

        /// <inheritdoc/>
        public bool TryGetSurface(Region region, RegionSurface surface, IReadOnlyList<MapObject> objects,
            out RegionSurfaceParameters parameters)
        {
            parameters = default;

            RegionTemplate template = m_regions.Find(region.Name);
            if (template == null)
                return false;

            bool floor = surface == RegionSurface.Floor;
            TextureTemplate texture = floor ? template.Floor_tex : template.Ceil_tex;
            if (texture == null)
                return false;

            float angle = floor ? template.Floor_angle : template.Ceil_angle;
            float offsX = floor ? template.Floor_offs_x : template.Ceil_offs_x;
            float offsY = floor ? template.Floor_offs_y : template.Ceil_offs_y;
            Vector2 centre = FindCentre(template.Genius, objects);

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            // Translation of the rotation around the centre.
            float tx = centre.x - (centre.x * cos + centre.y * sin);
            float ty = centre.y - (-centre.x * sin + centre.y * cos);

            float scaleU = texture.Scale_x / ViewUnitsPerMapUnit;
            float scaleV = texture.Scale_y / ViewUnitsPerMapUnit;

            parameters.Texture = texture;
            parameters.UvRowU = new Vector3(-scaleU * cos, -scaleU * sin, -(texture.Scale_x * tx + offsX));
            parameters.UvRowV = new Vector3(-scaleV * sin, scaleV * cos, texture.Scale_y * ty + offsY);
            parameters.Brightness = 1f + template.Ambient + texture.Ambient;
            return true;
        }

        // The position of the first object of genius in map units, or the map origin.
        Vector2 FindCentre(ThingTemplate genius, IReadOnlyList<MapObject> objects)
        {
            if (genius == null)
                return Vector2.zero;

            var actor = genius as ActorTemplate;
            int typeId = (int)(actor != null ? AcknexObjectType.Actor : AcknexObjectType.Thing);
            foreach (MapObject o in objects)
            {
                if (o.TypeId != typeId)
                    continue;

                bool matches = actor != null ? m_actors.Matches(o.Name, actor) : m_things.Matches(o.Name, genius);
                if (matches)
                    return o.Position.WorldPosition / ViewUnitsPerMapUnit;
            }

            return Vector2.zero;
        }
    }
}
