using System.Collections.Generic;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// A modal window listing and editing the assets of one asset type of an extension.
    /// </summary>
    public interface IAssetWindow
    {
        /// <summary>The element to add to the dialog container.</summary>
        VisualElement Element { get; }

        /// <summary>Shows the window for the asset type at typeIndex (an index into
        /// IAssetWindowProvider.AssetTypes). usage describes the open map, which does not change
        /// while the window is open.</summary>
        void Open(IMapUsageProvider usage, int typeIndex);
    }

    /// <summary>
    /// Extension point for the asset window opened from the toolbar. An extension registers its own
    /// implementation with ServiceLocator; uWED core never registers one, so the toolbar entry stays
    /// hidden when none exists. Same shape as IWayManipulatorProvider.
    /// </summary>
    public interface IAssetWindowProvider
    {
        /// <summary>Label of the toolbar menu.</summary>
        string MenuTitle { get; }

        /// <summary>Display names of the asset types the window can edit, in menu order.</summary>
        IReadOnlyList<string> AssetTypes { get; }

        /// <summary>Constructs the window, built on the shared Manipulator uxml.</summary>
        IAssetWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings);
    }
}
