namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>The general-purpose skills of Walls, Regions, Things and Actors, as one property group.</summary>
    public static class SkillTemplateLayout
    {
        /// <summary>The Skill1..Skill8 fields, in two columns.</summary>
        public static readonly TemplatePropertyGroup Group = new TemplatePropertyGroup("Skills", new[]
        {
            "Skill1", "Skill2", "Skill3", "Skill4", "Skill5", "Skill6", "Skill7", "Skill8",
        }, columns: 2);
    }
}
