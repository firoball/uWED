using System;
using System.Collections.Generic;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// The WDL property tables of every importable Template type. Script properties that have no
    /// entry here (engine-only properties) are reported by the importer as not imported. The tables of
    /// the asset types are in AcknexAssetPropertyMaps.
    /// </summary>
    static class AcknexPropertyMaps
    {
        public static readonly PropertyMap<TextureTemplate> Texture = BuildTexture();
        public static readonly PropertyMap<WallTemplate> Wall = BuildWall();
        public static readonly PropertyMap<RegionTemplate> Region = BuildRegion();
        public static readonly PropertyMap<ThingTemplate> Thing = BuildThing();
        public static readonly PropertyMap<ActorTemplate> Actor = BuildActor();
        public static readonly PropertyMap<WayTemplate> Way = new PropertyMap<WayTemplate>();

        static Func<string, TextureTemplate> Textures(ImportContext c) => c.FindTexture;
        static Func<string, RegionTemplate> Regions(ImportContext c) => c.FindRegion;
        static Func<string, ThingTemplate> Things(ImportContext c) => c.FindThing;

        static void MapObjectFlags<T>(PropertyMap<T> m) where T : MapObjectTemplate
        {
            m.Float("Skill1", t => t.Skill1, (t, v) => t.Skill1 = v);
            m.Float("Skill2", t => t.Skill2, (t, v) => t.Skill2 = v);
            m.Float("Skill3", t => t.Skill3, (t, v) => t.Skill3 = v);
            m.Float("Skill4", t => t.Skill4, (t, v) => t.Skill4 = v);
            m.Float("Skill5", t => t.Skill5, (t, v) => t.Skill5 = v);
            m.Float("Skill6", t => t.Skill6, (t, v) => t.Skill6 = v);
            m.Float("Skill7", t => t.Skill7, (t, v) => t.Skill7 = v);
            m.Float("Skill8", t => t.Skill8, (t, v) => t.Skill8 = v);
            m.Flag("Flag1", t => t.Flag1, (t, v) => t.Flag1 = v);
            m.Flag("Flag2", t => t.Flag2, (t, v) => t.Flag2 = v);
            m.Flag("Flag3", t => t.Flag3, (t, v) => t.Flag3 = v);
            m.Flag("Flag4", t => t.Flag4, (t, v) => t.Flag4 = v);
            m.Flag("Flag5", t => t.Flag5, (t, v) => t.Flag5 = v);
            m.Flag("Flag6", t => t.Flag6, (t, v) => t.Flag6 = v);
            m.Flag("Flag7", t => t.Flag7, (t, v) => t.Flag7 = v);
            m.Flag("Flag8", t => t.Flag8, (t, v) => t.Flag8 = v);
        }

        static void BaseObject<T>(PropertyMap<T> m) where T : BaseObjectTemplate
        {
            m.Ref("Texture", t => t.Texture, (t, v) => t.Texture = v, Textures);
            m.Ref("Attach", t => t.Attach, (t, v) => t.Attach = v, Textures);
            m.Int("Map_color", t => t.Map_color, (t, v) => t.Map_color = v);
            m.Float("Dist", t => t.Dist, (t, v) => t.Dist = v);
            m.Text("If_near", t => t.If_near, (t, v) => t.If_near = v);
            m.Text("If_far", t => t.If_far, (t, v) => t.If_far = v);
            m.Text("If_hit", t => t.If_hit, (t, v) => t.If_hit = v);
            m.Text("If_arrived", t => t.If_arrived, (t, v) => t.If_arrived = v);
            m.Text("Each_cycle", t => t.Each_cycle, (t, v) => t.Each_cycle = v);
            m.Text("Each_tick", t => t.Each_tick, (t, v) => t.Each_tick = v);

            m.Flag("Far", t => t.Far, (t, v) => t.Far = v);
            m.Flag("Master", t => t.Master, (t, v) => t.Master = v);
            m.Flag("Save", t => t.Save, (t, v) => t.Save = v);
            m.Flag("Passable", t => t.Passable, (t, v) => t.Passable = v);
            m.Flag("Impassable", t => t.Impassable, (t, v) => t.Impassable = v);
            m.Flag("Invisible", t => t.Invisible, (t, v) => t.Invisible = v);
            m.Flag("Berkeley", t => t.Berkeley, (t, v) => t.Berkeley = v);
            m.Flag("Seen", t => t.Seen, (t, v) => t.Seen = v);
            m.Flag("Fragile", t => t.Fragile, (t, v) => t.Fragile = v);
            m.Flag("Sensitive", t => t.Sensitive, (t, v) => t.Sensitive = v);
            m.Flag("Immaterial", t => t.Immaterial, (t, v) => t.Immaterial = v);
            m.Flag("Liber", t => t.Liber, (t, v) => t.Liber = v);
            MapObjectFlags(m);
        }

        static PropertyMap<WallTemplate> BuildWall()
        {
            var m = new PropertyMap<WallTemplate>();
            BaseObject(m);
            m.Float("Offset_x", t => t.Offset_x, (t, v) => t.Offset_x = v);
            m.Float("Offset_y", t => t.Offset_y, (t, v) => t.Offset_y = v);
            m.Int("Position", t => t.Position, (t, v) => t.Position = v);
            m.Flag("Transparent", t => t.Transparent, (t, v) => t.Transparent = v);
            m.Flag("Curtain", t => t.Curtain, (t, v) => t.Curtain = v);
            m.Flag("Portcullis", t => t.Portcullis, (t, v) => t.Portcullis = v);
            m.Flag("Fence", t => t.Fence, (t, v) => t.Fence = v);
            return m;
        }

        static void ThingProperties<T>(PropertyMap<T> m) where T : ThingTemplate
        {
            BaseObject(m);
            m.Float("Height", t => t.Height, (t, v) => t.Height = v);
            m.Float("Thing_hgt", t => t.Thing_hgt, (t, v) => t.Thing_hgt = v);
            m.Float("Size_y", t => t.Size_y, (t, v) => t.Size_y = v);
            m.Flag("Ground", t => t.Ground, (t, v) => t.Ground = v);
            m.Flag("Candelaber", t => t.Candelaber, (t, v) => t.Candelaber = v);
            m.Flag("Flat", t => t.Flat, (t, v) => t.Flat = v);
        }

        static PropertyMap<ThingTemplate> BuildThing()
        {
            var m = new PropertyMap<ThingTemplate>();
            ThingProperties(m);
            return m;
        }

        static PropertyMap<ActorTemplate> BuildActor()
        {
            var m = new PropertyMap<ActorTemplate>();
            ThingProperties(m);
            m.Float("Waypoint", t => t.Waypoint, (t, v) => t.Waypoint = v);
            m.Float("Target_x", t => t.Target_x, (t, v) => t.Target_x = v);
            m.Float("Target_y", t => t.Target_y, (t, v) => t.Target_y = v);
            m.Float("Speed", t => t.Speed, (t, v) => t.Speed = v);
            m.Float("Vspeed", t => t.Vspeed, (t, v) => t.Vspeed = v);
            m.Float("Aspeed", t => t.Aspeed, (t, v) => t.Aspeed = v);
            m.Flag("Carefully", t => t.Carefully, (t, v) => t.Carefully = v);
            m.Custom("Target", ApplyTarget, ReadTarget, CopyTarget);
            return m;
        }

        static void ApplyTarget(ActorTemplate t, List<List<string>> sets, ImportContext c)
        {
            var values = ImportContext.LastValues(sets);
            if (values.Count == 0)
            {
                c.Warn("Target", "has no value; default kept");
                return;
            }

            string value = values[0];
            if (TryParseMode(value, out var mode))
            {
                t.Target = new ActorTargetRef { Kind = ActorTargetKind.Mode, Mode = mode };
                return;
            }

            int matches = 0;
            var target = c.ResolveTarget != null ? c.ResolveTarget(value, out matches) : null;
            if (target == null)
            {
                c.Warn("Target", $"refers to unknown Way, Wall, Thing or Actor '{value}'; default kept");
                return;
            }

            if (matches > 1)
                c.Warn("Target", "name exists as more than one Template type; used the first of Way, Actor, Thing, Wall");
            t.Target = target;
        }

        // The mode of an ActorTarget.X value; a plain "null" is the mode Null.
        static bool TryParseMode(string value, out ActorTargetMode mode)
        {
            mode = ActorTargetMode.Null;
            const string prefix = "ActorTarget.";
            string name;
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                name = value.Substring(prefix.Length).ToLowerInvariant();
            else if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
                name = "null";
            else
                return false;

            switch (name)
            {
                case "follow": mode = ActorTargetMode.Follow; return true;
                case "repel": mode = ActorTargetMode.Repel; return true;
                case "node0": mode = ActorTargetMode.Node0; return true;
                case "node1": mode = ActorTargetMode.Node1; return true;
                case "hold": mode = ActorTargetMode.Hold; return true;
                case "null": mode = ActorTargetMode.Null; return true;
                case "move": mode = ActorTargetMode.Move; return true;
                case "bullet": mode = ActorTargetMode.Bullet; return true;
                case "stick": mode = ActorTargetMode.Stick; return true;
                case "vertex": mode = ActorTargetMode.Vertex; return true;
                default: return false;
            }
        }

        static List<List<string>> ReadTarget(ActorTemplate t)
        {
            var target = t.Target;
            if (target == null)
                return null;

            string value = target.Kind == ActorTargetKind.Mode
                ? "ActorTarget." + target.Mode
                : target.Template != null ? target.Template.Name : null;
            return string.IsNullOrEmpty(value) ? null : new List<List<string>> { new List<string> { value } };
        }

        static void CopyTarget(ActorTemplate dst, ActorTemplate src)
        {
            var s = src.Target;
            dst.Target = s == null ? null : new ActorTargetRef { Kind = s.Kind, Mode = s.Mode, Template = s.Template };
        }

        static PropertyMap<RegionTemplate> BuildRegion()
        {
            var m = new PropertyMap<RegionTemplate>();
            m.Ref("Below", t => t.Below, (t, v) => t.Below = v, Regions);
            m.Ref("Floor_tex", t => t.Floor_tex, (t, v) => t.Floor_tex = v, Textures);
            m.Ref("Ceil_tex", t => t.Ceil_tex, (t, v) => t.Ceil_tex = v, Textures);
            m.Ref("Texture1", t => t.Texture1, (t, v) => t.Texture1 = v, Textures);
            m.Ref("Texture2", t => t.Texture2, (t, v) => t.Texture2 = v, Textures);
            m.Ref("Texture3", t => t.Texture3, (t, v) => t.Texture3 = v, Textures);
            m.Ref("Texture4", t => t.Texture4, (t, v) => t.Texture4 = v, Textures);
            m.Ref("Genius", t => t.Genius, (t, v) => t.Genius = v, Things);
            m.Float("Floor_hgt", t => t.Floor_hgt, (t, v) => t.Floor_hgt = v);
            m.Float("Ceil_hgt", t => t.Ceil_hgt, (t, v) => t.Ceil_hgt = v);
            m.Float("Floor_angle", t => t.Floor_angle, (t, v) => t.Floor_angle = v);
            m.Float("Ceil_angle", t => t.Ceil_angle, (t, v) => t.Ceil_angle = v);
            m.Float("Floor_offs_x", t => t.Floor_offs_x, (t, v) => t.Floor_offs_x = v);
            m.Float("Floor_offs_y", t => t.Floor_offs_y, (t, v) => t.Floor_offs_y = v);
            m.Float("Ceil_offs_x", t => t.Ceil_offs_x, (t, v) => t.Ceil_offs_x = v);
            m.Float("Ceil_offs_y", t => t.Ceil_offs_y, (t, v) => t.Ceil_offs_y = v);
            m.Float("Ambient", t => t.Ambient, (t, v) => t.Ambient = v);
            m.Float("Clip_dist", t => t.Clip_dist, (t, v) => t.Clip_dist = v);
            m.Text("If_enter", t => t.If_enter, (t, v) => t.If_enter = v);
            m.Text("If_leave", t => t.If_leave, (t, v) => t.If_leave = v);
            m.Text("If_dive", t => t.If_dive, (t, v) => t.If_dive = v);
            m.Text("If_arise", t => t.If_arise, (t, v) => t.If_arise = v);
            m.Text("Each_cycle", t => t.Each_cycle, (t, v) => t.Each_cycle = v);
            m.Text("Each_tick", t => t.Each_tick, (t, v) => t.Each_tick = v);

            m.Flag("Floor_ascend", t => t.Floor_ascend, (t, v) => t.Floor_ascend = v);
            m.Flag("Ceil_ascend", t => t.Ceil_ascend, (t, v) => t.Ceil_ascend = v);
            m.Flag("Floor_descend", t => t.Floor_descend, (t, v) => t.Floor_descend = v);
            m.Flag("Ceil_descend", t => t.Ceil_descend, (t, v) => t.Ceil_descend = v);
            m.Flag("Ceil_lifted", t => t.Ceil_lifted, (t, v) => t.Ceil_lifted = v);
            m.Flag("Floor_lifted", t => t.Floor_lifted, (t, v) => t.Floor_lifted = v);
            m.Flag("Lifted", t => t.Lifted, (t, v) => t.Lifted = v);
            m.Flag("Save", t => t.Save, (t, v) => t.Save = v);
            m.Flag("Save_all", t => t.Save_all, (t, v) => t.Save_all = v);
            m.Flag("Sticky", t => t.Sticky, (t, v) => t.Sticky = v);
            m.Flag("Base", t => t.Base, (t, v) => t.Base = v);
            MapObjectFlags(m);
            return m;
        }

        static PropertyMap<TextureTemplate> BuildTexture()
        {
            var m = new PropertyMap<TextureTemplate>();

            // Sides and Cycles first: they reshape the lists filled below.
            m.Int("Sides", t => t.Sides, (t, v) => t.Sides = v);
            m.Int("Cycles", t => t.Cycles, (t, v) => t.Cycles = v);
            m.Int("Frame", t => t.Frame, (t, v) => t.Frame = v);
            m.Text("Title", t => t.Title, (t, v) => t.Title = v);

            m.RefList("Bmaps", t => t.Bmaps, c => c.FindBmap);
            m.Ref("Flic", t => t.Flic, (t, v) => t.Flic = v, c => c.FindFlic);
            m.Ref("Model", t => t.Model, (t, v) => t.Model = v, c => c.FindModel);
            m.Ref("Sound", t => t.Sound, (t, v) => t.Sound = v, c => c.FindSound);
            m.Ref("Font", t => t.Font, (t, v) => t.Font = v, c => c.FindFont);

            m.FloatList("Delay", t => t.Delay);
            m.BoolList("Mirror", t => t.Mirror);
            m.FloatList("Offset_x", t => t.Offset_x);
            m.FloatList("Offset_y", t => t.Offset_y);
            m.FloatList("Scycles", t => t.Scycles);

            m.Float("Random", t => t.Random, (t, v) => t.Random = v);
            m.Float("Scale_x", t => t.Scale_x, (t, v) => t.Scale_x = v);
            m.Float("Scale_y", t => t.Scale_y, (t, v) => t.Scale_y = v);
            m.Alias("Scale_xy", ApplyScaleXY);
            m.Float("Ambient", t => t.Ambient, (t, v) => t.Ambient = v);
            m.Float("Albedo", t => t.Albedo, (t, v) => t.Albedo = v);
            m.Float("Radiance", t => t.Radiance, (t, v) => t.Radiance = v);
            m.Float("Svol", t => t.Svol, (t, v) => t.Svol = v);
            m.Float("Sdist", t => t.Sdist, (t, v) => t.Sdist = v);
            m.Float("Svdist", t => t.Svdist, (t, v) => t.Svdist = v);
            m.Float("Scycle", t => t.Scycle, (t, v) => t.Scycle = v);
            m.Int("Far_dist", t => t.Far_dist, (t, v) => t.Far_dist = v);
            m.Int("Far_color", t => t.Far_color, (t, v) => t.Far_color = v);
            m.Int("Map_color", t => t.Map_color, (t, v) => t.Map_color = v);
            m.Float("Pos_x", t => t.Pos_x, (t, v) => t.Pos_x = v);
            m.Float("Pos_y", t => t.Pos_y, (t, v) => t.Pos_y = v);
            m.Ref("Attach", t => t.Attach, (t, v) => t.Attach = v, Textures);
            m.Text("Touch", t => t.Touch, (t, v) => t.Touch = v);
            m.Text("If_touch", t => t.If_touch, (t, v) => t.If_touch = v);
            m.Text("If_release", t => t.If_release, (t, v) => t.If_release = v);
            m.Text("If_klick", t => t.If_klick, (t, v) => t.If_klick = v);

            m.Flag("Oneshot", t => t.Oneshot, (t, v) => t.Oneshot = v);
            m.Flag("Floor", t => t.Floor, (t, v) => t.Floor = v);
            m.Flag("Svis", t => t.Svis, (t, v) => t.Svis = v);
            m.Flag("Walking", t => t.Walking, (t, v) => t.Walking = v);
            m.Flag("Standby", t => t.Standby, (t, v) => t.Standby = v);
            m.Flag("Reflect", t => t.Reflect, (t, v) => t.Reflect = v);
            m.Flag("Rope", t => t.Rope, (t, v) => t.Rope = v);
            m.Flag("Ghost", t => t.Ghost, (t, v) => t.Ghost = v);
            m.Flag("Diaphanous", t => t.Diaphanous, (t, v) => t.Diaphanous = v);
            m.Flag("Behind", t => t.Behind, (t, v) => t.Behind = v);
            m.Flag("Shadow", t => t.Shadow, (t, v) => t.Shadow = v);
            m.Flag("Lightmap", t => t.Lightmap, (t, v) => t.Lightmap = v);
            m.Flag("Sky", t => t.Sky, (t, v) => t.Sky = v);
            m.Flag("Wire", t => t.Wire, (t, v) => t.Wire = v);
            m.Flag("Cluster", t => t.Cluster, (t, v) => t.Cluster = v);
            m.Flag("No_clip", t => t.No_clip, (t, v) => t.No_clip = v);
            m.Flag("Clip", t => t.Clip, (t, v) => t.Clip = v);
            m.Flag("Sloop", t => t.Sloop, (t, v) => t.Sloop = v);
            m.Flag("Condensed", t => t.Condensed, (t, v) => t.Condensed = v);
            m.Flag("Narrow", t => t.Narrow, (t, v) => t.Narrow = v);
            m.Flag("Save", t => t.Save, (t, v) => t.Save = v);
            return m;
        }

        // SCALE_XY gives one value for both axes, or one per axis.
        static void ApplyScaleXY(TextureTemplate t, List<List<string>> sets, ImportContext c)
        {
            var values = ImportContext.LastValues(sets);
            if (values.Count == 0)
            {
                c.Warn("Scale_xy", "has no value; default kept");
                return;
            }
            if (!ImportContext.TryParseFloat(values[0], out float x))
            {
                c.Warn("Scale_xy", $"expected a number, got '{values[0]}'; default kept");
                return;
            }
            float y = x;
            if (values.Count > 1 && !ImportContext.TryParseFloat(values[1], out y))
            {
                c.Warn("Scale_xy", $"expected a number, got '{values[1]}'; default kept");
                return;
            }
            t.Scale_x = x;
            t.Scale_y = y;
        }
    }
}
