using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>The registry of one Template type.</summary>
    public class TemplateRegistry<T> : NamedAssetRegistry<T> where T : TemplateAsset
    {
        /// <summary>Creates the registry and loads its current contents from storage.</summary>
        public TemplateRegistry(IAssetStorageService storage) : base(storage) { }
    }
}
