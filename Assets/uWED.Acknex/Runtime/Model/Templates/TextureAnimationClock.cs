using System;
using System.Collections.Generic;
using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Drives the animation of every TextureTemplate that has subscribers to its DisplayTextureChanged.
    /// The host supplies the tick source once with PumpStarter (the editor uses its update loop); the
    /// pump runs only while at least one TextureTemplate has subscribers. Without a PumpStarter the
    /// images stay on their first frame.
    /// </summary>
    public static class TextureAnimationClock
    {
        static readonly HashSet<TextureTemplate> s_active = new();
        static readonly List<TextureTemplate> s_buffer = new();
        static Func<Action, Action> s_pumpStarter;
        static Action s_stopPump;

        /// <summary>Starts a tick source: it is given the action to call on every tick and returns the
        /// action that stops the ticks again.</summary>
        public static Func<Action, Action> PumpStarter
        {
            get => s_pumpStarter;
            set
            {
                s_stopPump?.Invoke();
                s_stopPump = null;
                s_pumpStarter = value;
                StartPumpIfNeeded();
            }
        }

        internal static void Register(TextureTemplate template)
        {
            if (s_active.Add(template))
                StartPumpIfNeeded();
        }

        internal static void Unregister(TextureTemplate template)
        {
            if (!s_active.Remove(template) || s_active.Count > 0)
                return;

            s_stopPump?.Invoke();
            s_stopPump = null;
        }

        static void StartPumpIfNeeded()
        {
            if (s_stopPump == null && s_pumpStarter != null && s_active.Count > 0)
                s_stopPump = s_pumpStarter(Tick);
        }

        static void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            s_buffer.Clear();
            s_buffer.AddRange(s_active);
            foreach (var template in s_buffer)
            {
                if (template != null)
                    template.Advance(now);
            }
        }
    }
}
