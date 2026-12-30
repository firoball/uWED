using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>The use of one Template type by the names in a map.</summary>
    /// <typeparam name="T">The asset type the usage is asked for.</typeparam>
    public interface ITemplateUsage<T>
    {
        /// <summary>True if template is the fallback of instances without a Name.</summary>
        bool IsDefault(T template);

        /// <summary>True if an instance with the given name uses template.</summary>
        bool Matches(string instanceName, T template);

        /// <summary>Number of instances using template, from countByName (instance name -> count).</summary>
        int CountUsers(IReadOnlyDictionary<string, int> countByName, T template);
    }

    /// <summary>
    /// Resolves the Template matching a placed Instance's Name against a NamedAssetRegistry&lt;T&gt;,
    /// creating and registering a new blank one first if nothing matches yet. The map (WMP) format only
    /// ever holds plain base uWED types, never an Acknex subclass, so a placed Instance (a Segment,
    /// MapObject, etc.) is never anything more than its own Name string - the Template it maps to is
    /// found purely by matching that Name, which fails to match only because the WDL defining it hasn't
    /// been parsed yet. An Instance with no Name of its own yet (e.g. a Wall Segment just drawn in the
    /// editor, before it's ever been assigned one) resolves to the reserved DefaultName Template instead
    /// - the same shared fallback every such not-yet-named Instance of this type gets, auto-created under
    /// that reserved Name the first time it's needed, exactly like any other unmatched Name. DefaultName
    /// is per-type ("__defaultwall", "__defaultregion", ...), not a single shared "__default" - the map
    /// editor itself could tell identical Names on different node types apart (Wall/Region/etc. each get
    /// their own NamedAssetRegistry&lt;T&gt;), but WDL's own name space is flat across every node type, so a
    /// bare "__default" would collide the moment more than one type needed a fallback. Stateless and
    /// reusable as-is for every Template type - NamedAssetRegistry&lt;T&gt; stays pure storage with no
    /// opinion on when a T should be created; this class is where that "no match -&gt; create a default"
    /// policy lives instead, so a Template type whose resolution policy ever needs to differ (e.g. warn
    /// instead of auto-create) gets its own resolver in its place, without NamedAssetRegistry or any other
    /// type's resolver having to change.
    /// </summary>
    public class TemplateResolver<T> : ITemplateUsage<T> where T : TemplateAsset
    {
        const string TemplateTypeNameSuffix = "Template";

        /// <summary>The reserved Name of this type's fallback Template, used whenever an Instance has no
        /// Name of its own yet - "__default" plus T's own name with its "Template" suffix stripped and
        /// lowercased (e.g. WallTemplate -&gt; "__defaultwall"), then run through NameSanitizer like every
        /// other Name this resolver produces, so the reserved fallback is always a legal WDL identifier too.
        /// Lowercased and built up front rather than left to NameSanitizer alone, so every Template type's
        /// fallback Name is guaranteed both non-colliding in WDL's flat name space and, via its leading
        /// underscores, sorted ahead of every ordinary Name in an alphabetically-ordered Template picker.</summary>
        public static readonly string DefaultName = NameSanitizer.Sanitize("__default" + StripTemplateSuffix(typeof(T).Name).ToLowerInvariant());

        readonly NamedAssetRegistry<T> m_registry;
        bool m_loggedEmptyNameFallback;
        readonly HashSet<string> m_warnedConflicts = new HashSet<string>();

        /// <summary>Resolves against this one registry for the lifetime of this resolver.</summary>
        public TemplateResolver(NamedAssetRegistry<T> registry)
        {
            m_registry = registry;
        }

        /// <summary>Looks up the T matching name, creating and registering a new blank one first if none
        /// exists yet. A null or empty name resolves to DefaultName instead of an unnamed Template. name
        /// is sanitized before the lookup, not just before creating - Get must compare against the same
        /// sanitized form every registered Name is stored under (via Create/Clone), or a not-yet-sanitized
        /// name (e.g. straight off a Segment the map editor never enforced WDL syntax on) would never
        /// match an existing entry and this would call Create over and over, one duplicate per call. Logs
        /// an info message the first time this resolver falls back to DefaultName (once per resolver
        /// instance, not once per empty-named Instance - a map can carry many, and repeating the same line
        /// for each one is noise, not information) and every time no match exists yet (a new T is about to
        /// be created - this one already only fires once per distinct name, since Get succeeds on every
        /// call after the first).</summary>
        public T Resolve(string name)
        {
            name = Normalize(name);
            if (name == DefaultName && !m_loggedEmptyNameFallback)
            {
                Debug.Log($"TemplateResolver<{typeof(T).Name}>: empty name resolved to the default Template '{DefaultName}'.");
                m_loggedEmptyNameFallback = true;
            }

            var existing = m_registry.Get(name);
            if (existing != null)
                return existing;

            Debug.Log($"TemplateResolver<{typeof(T).Name}>: no Template found for '{name}' - creating a new one.");
            return m_registry.Create(name);
        }

        /// <summary>Looks up the T matching name with the same rules as Resolve, but never creates or logs
        /// anything: returns null if there is none. Meant for read-only lookups that run often.</summary>
        public T Find(string name)
        {
            return m_registry.ByName.TryGetValue(Normalize(name), out var template) ? template : null;
        }

        /// <summary>Makes sure a T exists for every name in names, creating a blank one for each name that
        /// has none, and returns how many were created. Does not log per name. A name already used by a
        /// Template of another type sharing the namespace is skipped with one warning, since a Template
        /// cannot be created under it.</summary>
        public int EnsureAll(IEnumerable<string> names)
        {
            int created = 0;
            m_registry.BeginBatch();
            try
            {
                foreach (var name in names)
                {
                    string normalized = Normalize(name);
                    if (m_registry.Get(normalized) != null)
                        continue;

                    if (m_registry.IsNameTaken(normalized))
                    {
                        if (m_warnedConflicts.Add(normalized))
                            Debug.LogWarning($"TemplateResolver<{typeof(T).Name}>: '{normalized}' is used by another Template type; no Template was created for it.");
                        continue;
                    }

                    m_registry.CreateGenerated(normalized);
                    created++;
                }
            }
            finally
            {
                m_registry.EndBatch();
            }
            return created;
        }

        /// <summary>The name an Instance name stands for: sanitized, or DefaultName if it is empty or
        /// nothing is left after sanitizing.</summary>
        static string Normalize(string instanceName)
        {
            string sanitized = string.IsNullOrEmpty(instanceName) ? string.Empty : NameSanitizer.Sanitize(instanceName);
            return sanitized.Length == 0 ? DefaultName : sanitized;
        }

        /// <summary>Resolves every name in names, creating and registering a default T for any that
        /// don't match one yet. Used to populate the registry up front from a full Instance-Name list
        /// (e.g. every Segment's Name in a freshly loaded map) rather than waiting for each one to be
        /// resolved lazily as its own Manipulator is opened. Wrapped in a single registry batch (a no-op on
        /// a storage backend that doesn't support one) rather than paying each Create's own per-operation
        /// cost individually - the difference between one deferred save and dozens of immediate ones over
        /// a whole map's worth of unresolved names.</summary>
        public void ResolveAll(IEnumerable<string> names)
        {
            m_registry.BeginBatch();
            try
            {
                foreach (var name in names)
                    Resolve(name);
            }
            finally
            {
                m_registry.EndBatch();
            }
        }

        /// <inheritdoc/>
        public bool IsDefault(T template) => template.Name == DefaultName;

        /// <summary>True if an Instance with the given name resolves to template, using the same rules as
        /// Resolve: an empty name belongs to the default Template, every other name is sanitized first.</summary>
        public bool Matches(string instanceName, T template)
        {
            return Normalize(instanceName) == template.Name;
        }

        /// <summary>Number of Instances resolving to template, summing the counts of every name in
        /// countByName (Instance name -&gt; number of Instances carrying it) that matches it.</summary>
        public int CountUsers(IReadOnlyDictionary<string, int> countByName, T template)
        {
            int count = 0;
            foreach (var entry in countByName)
            {
                if (Matches(entry.Key, template))
                    count += entry.Value;
            }
            return count;
        }

        static string StripTemplateSuffix(string typeName) => typeName.EndsWith(TemplateTypeNameSuffix)
            ? typeName.Substring(0, typeName.Length - TemplateTypeNameSuffix.Length)
            : typeName;
    }
}
