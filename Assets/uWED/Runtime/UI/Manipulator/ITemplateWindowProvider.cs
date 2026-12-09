using System.Collections.Generic;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// A modal window listing and editing the reusable property sets (Templates) of one Template type of
    /// an extension.
    /// </summary>
    public interface ITemplateWindow
    {
        /// <summary>The element to add to the dialog container.</summary>
        VisualElement Element { get; }

        /// <summary>Shows the window for the Template type at typeIndex (an index into
        /// ITemplateWindowProvider.TemplateTypes). usage describes the open map, which does not change
        /// while the window is open.</summary>
        void Open(IMapUsageProvider usage, int typeIndex);
    }

    /// <summary>
    /// Extension point for the Template window opened from the toolbar. An extension (e.g. uWED.Acknex)
    /// registers its own implementation with ServiceLocator; uWED core never registers one, so the
    /// toolbar entry stays hidden when none exists. Same shape as IWayManipulatorProvider.
    /// </summary>
    public interface ITemplateWindowProvider
    {
        /// <summary>Display names of the Template types the window can edit, in menu order.</summary>
        IReadOnlyList<string> TemplateTypes { get; }

        /// <summary>Constructs the window, built on the shared Manipulator uxml.</summary>
        ITemplateWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings);
    }
}
