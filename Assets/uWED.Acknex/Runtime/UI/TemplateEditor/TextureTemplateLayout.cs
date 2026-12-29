using System.Collections.Generic;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Which TextureTemplate properties are shown, and how they are grouped. Shared by every host of the
    /// Template fields (Template window, Inspector). Title is left as a
    /// placeholder: the text fields sanitize their input into identifiers. Scycle is not shown:
    /// Scycles carries the per-cycle values. The Flags and Geometry notes cover the properties known only
    /// as WDL keywords.
    /// </summary>
    public static class TextureTemplateLayout
    {
        /// <summary>The property groups in display order.</summary>
        public static readonly IReadOnlyList<TemplatePropertyGroup> Groups = new[]
        {
            new TemplatePropertyGroup("Animation", new[]
            {
                "Sides", "Cycles", "Frame", "Random", "Bmaps", "Flic", "Model", "Delay", "Offset_x", "Offset_y",
            },
                note: "The image comes from the Bmaps, a Flic or a Model; which one is used when several are set is not documented. "
                    + "Bmaps and the offsets have one entry per side (row) and cycle (column), Mirror is set per side in the Bmaps list, Delay one per cycle (columns).",
                labels: new Dictionary<string, string>
                {
                    ["Bmaps"] = "Bmaps (rows: Sides, columns: Cycles)",
                    ["Offset_x"] = "Offset_x (rows: Sides, columns: Cycles)",
                    ["Offset_y"] = "Offset_y (rows: Sides, columns: Cycles)",
                    ["Delay"] = "Delay (columns: Cycles)",
                }, showPreview: true),
            new TemplatePropertyGroup("Geometry", new[]
            {
                "Scale_x", "Scale_y", "Pos_x", "Pos_y", "Far_dist", "Far_color", "Map_color", "Attach", "Font",
            }, placeholders: new[] { "Title" },
                note: "Far_dist, Far_color and Map_color are keywords of the WDL texture block; their meaning is not documented."),
            new TemplatePropertyGroup("Light", new[] { "Ambient", "Albedo", "Radiance" }),
            new TemplatePropertyGroup("Sound", new[] { "Sound", "Svol", "Sdist", "Svdist", "Scycles" },
                labels: new Dictionary<string, string> { ["Scycles"] = "Scycles (columns: Cycles)" }),
            new TemplatePropertyGroup("Flags", new[]
            {
                "Ghost", "Diaphanous", "Behind", "Shadow", "Lightmap", "Sky", "Wire", "Cluster",
                "No_clip", "Clip", "Sloop", "Condensed", "Narrow", "Save", "Oneshot", "Reflect",
                "Floor", "Svis", "Walking", "Standby", "Rope",
            }, columns: 3, clearAllButton: true,
                note: "Floor, Svis, Walking, Standby and Rope are known only as WDL texture flag keywords; their meaning is not documented."),
            new TemplatePropertyGroup("Actions", new[] { "Touch", "If_touch", "If_release", "If_klick" }),
        };
    }
}
