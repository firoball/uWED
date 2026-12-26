using System;

namespace uWED.Runtime.Core.Map.Container
{
    /// <summary>
    /// Identifies the folder scope a map's names are resolved in: a resource and the main script within it.
    /// Names only need to be unique within one scope. A map without a resource or script uses Default.
    /// </summary>
    public readonly struct ScopeId : IEquatable<ScopeId>
    {
        /// <summary>Name used for a missing resource or script.</summary>
        public const string DefaultName = "default";

        /// <summary>The scope of a map loaded without a resource or script.</summary>
        public static ScopeId Default => new ScopeId(DefaultName, DefaultName);

        /// <summary>Name of the resource, never empty.</summary>
        public string Resource { get; }

        /// <summary>Name of the main script within the resource, never empty.</summary>
        public string Script { get; }

        /// <summary>Creates a scope; a null or empty part becomes DefaultName.</summary>
        public ScopeId(string resource, string script)
        {
            Resource = string.IsNullOrEmpty(resource) ? DefaultName : resource;
            Script = string.IsNullOrEmpty(script) ? DefaultName : script;
        }

        /// <inheritdoc/>
        public bool Equals(ScopeId other) => Resource == other.Resource && Script == other.Script;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is ScopeId other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Resource, Script);

        /// <inheritdoc/>
        public override string ToString() => $"{Resource}/{Script}";
    }
}
