using System;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// The fixed targets of an Actor, the WDL ActorTarget values. The numeric values are stored in
    /// assets and must not change.
    /// </summary>
    public enum ActorTargetMode
    {
        Follow = 0,
        Repel = 1,
        Node0 = 2,
        Node1 = 3,
        Hold = 4,
        Null = 5,
        Move = 6,
        Bullet = 7,
        Stick = 8,
        Vertex = 9,
    }

    /// <summary>What an Actor's Target points at. The numeric values are stored in assets and must not change.</summary>
    public enum ActorTargetKind
    {
        /// <summary>A fixed mode; Mode is the active field.</summary>
        Mode = 0,
        /// <summary>A Way Template.</summary>
        Way = 1,
        /// <summary>A Thing Template.</summary>
        Thing = 2,
        /// <summary>A Wall Template.</summary>
        Wall = 3,
        /// <summary>An Actor Template.</summary>
        Actor = 4,
    }

    /// <summary>
    /// An Actor's Target: either a fixed mode or a reference to a Way, Wall, Thing or Actor Template,
    /// mirroring AcknexCSApi's multi-typed BaseObject.Target. Kind says which field is active, and
    /// Template must be of the type Kind names. Compares by value.
    /// </summary>
    [Serializable]
    public class ActorTargetRef : IEquatable<ActorTargetRef>
    {
        /// <summary>Which field below is active.</summary>
        public ActorTargetKind Kind;
        /// <summary>The selected mode. Meaningful when Kind == Mode.</summary>
        public ActorTargetMode Mode;
        /// <summary>The targeted Template. Meaningful when Kind is not Mode.</summary>
        public TemplateAsset Template;

        /// <summary>The Template type a Kind refers to, or null for Mode.</summary>
        public static Type TemplateTypeOf(ActorTargetKind kind)
        {
            switch (kind)
            {
                case ActorTargetKind.Way: return typeof(WayTemplate);
                case ActorTargetKind.Thing: return typeof(ThingTemplate);
                case ActorTargetKind.Wall: return typeof(WallTemplate);
                case ActorTargetKind.Actor: return typeof(ActorTemplate);
                default: return null;
            }
        }

        public bool Equals(ActorTargetRef other)
        {
            if (other is null)
                return false;
            return Kind == other.Kind && Mode == other.Mode && Template == other.Template;
        }

        public override bool Equals(object obj) => Equals(obj as ActorTargetRef);

        public override int GetHashCode() => HashCode.Combine(Kind, Mode, Template);
    }
}
