using System;
using UnityEngine;
using uWED.Acknex.Runtime.Model;
using uWED.Runtime.Core.Drawers;
using uWED.Runtime.Core.Map.Model;

namespace uWED.Acknex.Runtime.UI.Inspector
{
    /// <summary>Colors Actors red and the Player blue. Things keep the default color. Other item types have no type color.</summary>
    public sealed class AcknexItemColorProvider : IItemColorProvider
    {
        static readonly Color s_actor = new Color(0.9f, 0.1f, 0.1f, 1.0f);
        static readonly Color s_player = new Color(0.1f, 0.5f, 1.0f, 1.0f);

        /// <inheritdoc/>
        public Color? GetColor(Type itemType, int typeId)
        {
            if (itemType != typeof(MapObject))
                return null;

            switch ((AcknexObjectType)typeId)
            {
                case AcknexObjectType.Actor: return s_actor;
                case AcknexObjectType.Player: return s_player;
                default: return null;
            }
        }
    }
}
