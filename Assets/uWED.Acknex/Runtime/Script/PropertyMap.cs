using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// Table tying the WDL properties of one script type to the fields of one Template class. Every
    /// entry knows how to read its value from script data into the Template (Apply), how to write it
    /// back as script values (Read) and how to copy it between two Templates (Copy), so the same table
    /// serves importing, a later export, and resetting a Template to its defaults. Property names are
    /// matched case-insensitively. Flags are handled as one group, the WDL FLAGS property.
    /// </summary>
    sealed class PropertyMap<T> where T : TemplateAsset
    {
        const string FlagsProperty = "Flags";

        sealed class Entry
        {
            public string Name;
            public Action<T, List<List<string>>, ImportContext> Apply;
            public Func<T, List<List<string>>> Read;
            public Action<T, T> Copy;
        }

        sealed class FlagEntry
        {
            public string Name;
            public Func<T, bool> Get;
            public Action<T, bool> Set;
        }

        readonly List<Entry> m_entries = new List<Entry>();
        readonly List<FlagEntry> m_flags = new List<FlagEntry>();
        readonly Dictionary<string, FlagEntry> m_flagsByName = new Dictionary<string, FlagEntry>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> m_known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FlagsProperty };

        static List<List<string>> Sets(string value) => new List<List<string>> { new List<string> { value } };

        void Add(Entry entry)
        {
            m_entries.Add(entry);
            m_known.Add(entry.Name);
        }

        /// <summary>A number property.</summary>
        public void Float(string name, Func<T, float> get, Action<T, float> set)
        {
            Add(new Entry
            {
                Name = name,
                Apply = (t, sets, c) => { if (c.TryGetFloat(name, sets, out float v)) set(t, v); },
                Read = t => Sets(ImportContext.Format(get(t))),
                Copy = (dst, src) => set(dst, get(src)),
            });
        }

        /// <summary>A whole-number property.</summary>
        public void Int(string name, Func<T, int> get, Action<T, int> set)
        {
            Add(new Entry
            {
                Name = name,
                Apply = (t, sets, c) => { if (c.TryGetInt(name, sets, out int v)) set(t, v); },
                Read = t => Sets(get(t).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                Copy = (dst, src) => set(dst, get(src)),
            });
        }

        /// <summary>A text property (function names, titles).</summary>
        public void Text(string name, Func<T, string> get, Action<T, string> set)
        {
            Add(new Entry
            {
                Name = name,
                Apply = (t, sets, c) =>
                {
                    var values = ImportContext.LastValues(sets);
                    if (values.Count == 0)
                    {
                        c.Warn(name, "has no value; default kept");
                        return;
                    }
                    if (values.Count > 1)
                        c.Warn(name, "has more than one value; extra values ignored");
                    set(t, ImportContext.Unquote(values[0]));
                },
                Read = t => string.IsNullOrEmpty(get(t)) ? null : Sets(get(t)),
                Copy = (dst, src) => set(dst, get(src)),
            });
        }

        /// <summary>A reference to another Template by name. The finder picks the lookup for the
        /// referenced type from the import context.</summary>
        public void Ref<TRef>(string name, Func<T, TRef> get, Action<T, TRef> set,
            Func<ImportContext, Func<string, TRef>> finder) where TRef : TemplateAsset
        {
            Add(new Entry
            {
                Name = name,
                Apply = (t, sets, c) =>
                {
                    var values = ImportContext.LastValues(sets);
                    if (values.Count == 0)
                    {
                        c.Warn(name, "has no value; default kept");
                        return;
                    }
                    string value = values[0];
                    if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
                    {
                        set(t, null);
                        return;
                    }
                    var lookup = finder(c);
                    TRef found = lookup?.Invoke(value);
                    if (found == null)
                        c.Warn(name, $"refers to unknown {typeof(TRef).Name.Replace("Template", string.Empty)} '{value}'; reference kept as is");
                    else
                        set(t, found);
                },
                Read = t => get(t) != null ? Sets(get(t).Name) : null,
                Copy = (dst, src) => set(dst, get(src)),
            });
        }

        /// <summary>A flag, one value of the WDL FLAGS property.</summary>
        public void Flag(string name, Func<T, bool> get, Action<T, bool> set)
        {
            var flag = new FlagEntry { Name = name, Get = get, Set = set };
            m_flags.Add(flag);
            m_flagsByName[name] = flag;
        }

        /// <summary>A property needing its own conversion. read and copy may be null.</summary>
        public void Custom(string name, Action<T, List<List<string>>, ImportContext> apply,
            Func<T, List<List<string>>> read, Action<T, T> copy)
        {
            Add(new Entry { Name = name, Apply = apply, Read = read, Copy = copy });
        }

        /// <summary>A list of numbers filled by position into the Template's existing list; the list
        /// length is the Template's business (see TextureTemplate.SetShape).</summary>
        public void FloatList(string name, Func<T, List<float>> list)
        {
            Custom(name,
                (t, sets, c) =>
                {
                    var values = ImportContext.LastValues(sets);
                    var target = list(t);
                    for (int i = 0; i < values.Count; i++)
                    {
                        if (i >= target.Count)
                        {
                            c.Warn(name, "has more values than the Template has entries; extra values ignored");
                            break;
                        }
                        if (ImportContext.TryParseFloat(values[i], out float v))
                            target[i] = v;
                        else
                            c.Warn(name, $"expected a number, got '{values[i]}'; default kept");
                    }
                },
                t =>
                {
                    var values = new List<string>();
                    foreach (float f in list(t))
                        values.Add(ImportContext.Format(f));
                    return new List<List<string>> { values };
                },
                (dst, src) =>
                {
                    var d = list(dst);
                    var s = list(src);
                    d.Clear();
                    d.AddRange(s);
                });
        }

        /// <summary>A list of references to other Templates by name, filled by position into the Template's
        /// existing list. The value null clears an entry.</summary>
        public void RefList<TRef>(string name, Func<T, List<TRef>> list, Func<ImportContext, Func<string, TRef>> finder)
            where TRef : TemplateAsset
        {
            Custom(name,
                (t, sets, c) =>
                {
                    var values = ImportContext.LastValues(sets);
                    var target = list(t);
                    var lookup = finder(c);
                    for (int i = 0; i < values.Count; i++)
                    {
                        if (i >= target.Count)
                        {
                            c.Warn(name, "has more values than the Template has entries; extra values ignored");
                            break;
                        }
                        if (string.Equals(values[i], "null", StringComparison.OrdinalIgnoreCase))
                        {
                            target[i] = null;
                            continue;
                        }
                        TRef found = lookup?.Invoke(values[i]);
                        if (found == null)
                            c.Warn(name, $"refers to unknown {typeof(TRef).Name} '{values[i]}'; entry left empty");
                        else
                            target[i] = found;
                    }
                },
                t =>
                {
                    var values = new List<string>();
                    foreach (var item in list(t))
                        values.Add(item != null ? item.Name : "null");
                    return new List<List<string>> { values };
                },
                (dst, src) =>
                {
                    var d = list(dst);
                    var s = list(src);
                    d.Clear();
                    d.AddRange(s);
                });
        }

        /// <summary>A list of on/off values (any non-zero number is on).</summary>
        public void BoolList(string name, Func<T, List<bool>> list)
        {
            Custom(name,
                (t, sets, c) =>
                {
                    var values = ImportContext.LastValues(sets);
                    var target = list(t);
                    for (int i = 0; i < values.Count; i++)
                    {
                        if (i >= target.Count)
                        {
                            c.Warn(name, "has more values than the Template has entries; extra values ignored");
                            break;
                        }
                        if (ImportContext.TryParseFloat(values[i], out float v))
                            target[i] = v != 0f;
                        else
                            c.Warn(name, $"expected a number, got '{values[i]}'; default kept");
                    }
                },
                t =>
                {
                    var values = new List<string>();
                    foreach (bool b in list(t))
                        values.Add(b ? "1" : "0");
                    return new List<List<string>> { values };
                },
                (dst, src) =>
                {
                    var d = list(dst);
                    var s = list(src);
                    d.Clear();
                    d.AddRange(s);
                });
        }

        /// <summary>Marks a property as handled elsewhere (it contributes to other entries) so it is not
        /// reported as unmapped.</summary>
        public void Alias(string name, Action<T, List<List<string>>, ImportContext> apply)
        {
            Custom(name, apply, null, null);
        }

        /// <summary>Fills target from the item's properties. With reset, target is first set to the
        /// defaults of a new Template, so that properties missing from the script end up at their default
        /// like in a freshly created item.</summary>
        public void Apply(T target, Dictionary<string, List<List<string>>> properties, ImportContext context, bool reset)
        {
            if (reset)
                ResetToDefaults(target);

            var lookup = new Dictionary<string, List<List<string>>>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in properties)
            {
                if (lookup.TryGetValue(kv.Key, out var existing))
                    existing.AddRange(kv.Value);
                else
                    lookup.Add(kv.Key, new List<List<string>>(kv.Value));
            }

            foreach (var entry in m_entries)
            {
                if (lookup.TryGetValue(entry.Name, out var sets))
                    entry.Apply(target, sets, context);
            }

            if (lookup.TryGetValue(FlagsProperty, out var flagSets))
                ApplyFlags(target, flagSets, context);

            foreach (var key in lookup.Keys)
            {
                if (!m_known.Contains(key))
                    context.Issues.Add($"{context.ScriptType}.{key}: no matching Template field; not imported", context.ItemName);
            }
        }

        void ApplyFlags(T target, List<List<string>> sets, ImportContext context)
        {
            foreach (var set in sets)
            {
                foreach (string value in set)
                {
                    if (m_flagsByName.TryGetValue(value, out var flag))
                        flag.Set(target, true);
                    else
                        context.Issues.Add($"{context.ScriptType}.Flags: no Template flag '{value}'; not imported", context.ItemName);
                }
            }
        }

        /// <summary>The Template's mapped properties as script values (property -> value sets); flags
        /// are returned as the FLAGS property. Properties without a value are left out.</summary>
        public Dictionary<string, List<List<string>>> Export(T source)
        {
            var result = new Dictionary<string, List<List<string>>>();
            foreach (var entry in m_entries)
            {
                var values = entry.Read?.Invoke(source);
                if (values != null)
                    result[entry.Name] = values;
            }

            var flags = new List<string>();
            foreach (var flag in m_flags)
            {
                if (flag.Get(source))
                    flags.Add(flag.Name);
            }
            if (flags.Count > 0)
                result[FlagsProperty] = new List<List<string>> { flags };

            return result;
        }

        void ResetToDefaults(T target)
        {
            T defaults = ScriptableObject.CreateInstance<T>();
            try
            {
                foreach (var entry in m_entries)
                    entry.Copy?.Invoke(target, defaults);
                foreach (var flag in m_flags)
                    flag.Set(target, flag.Get(defaults));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }
    }
}
