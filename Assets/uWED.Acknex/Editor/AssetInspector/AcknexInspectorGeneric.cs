using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>AcknexInspector for one asset type: finds the type's registry.</summary>
    /// <typeparam name="T">The inspected asset type.</typeparam>
    public abstract class AcknexInspector<T> : AcknexInspector where T : AcknexAsset
    {
        /// <summary>The registry of T from the ServiceLocator, or null if none is registered.</summary>
        protected override INamedAssetRegistry Registry
            => ServiceLocator.TryGet<NamedAssetRegistry<T>>(out var registry) ? registry : null;
    }
}
