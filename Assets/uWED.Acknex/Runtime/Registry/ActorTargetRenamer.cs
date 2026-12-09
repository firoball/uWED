using System;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>
    /// Keeps the by-name Targets of Actor Templates in step with renamed Ways, Things and Actors: an
    /// ActorTargetRef stores the target's Name as a string, so a rename has to be followed there.
    /// </summary>
    public class ActorTargetRenamer
    {
        readonly TemplateRegistry<ActorTemplate> m_actors;

        /// <summary>Rewrites the Targets of the Templates registered in actors.</summary>
        public ActorTargetRenamer(TemplateRegistry<ActorTemplate> actors)
        {
            m_actors = actors;
        }

        /// <summary>Points every Actor Template targeting the Way oldName at newName. Returns the number
        /// of Templates changed.</summary>
        public int RenameWay(string oldName, string newName)
            => Rewrite(target => target.Kind == ActorTargetKind.Way && target.WayName == oldName, target => target.WayName = newName);

        /// <summary>Points every Actor Template targeting the Thing or Actor oldName at newName. Returns the
        /// number of Templates changed.</summary>
        public int RenameObject(string oldName, string newName)
            => Rewrite(target => target.Kind == ActorTargetKind.Object && target.ObjectName == oldName, target => target.ObjectName = newName);

        int Rewrite(Func<ActorTargetRef, bool> matches, Action<ActorTargetRef> apply)
        {
            int changed = 0;
            foreach (var actor in m_actors.Choices)
            {
                if (actor == null || actor.Target == null || !matches(actor.Target))
                    continue;

                apply(actor.Target);
                m_actors.MarkDirty(actor);
                changed++;
            }

            return changed;
        }
    }
}
