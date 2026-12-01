#if UNITY_5_3_OR_NEWER
using PBBox.Core.AssetManagement;

namespace PBBox.Core.Views.Unity
{

    public class BindViewPrefabAttribute : BindViewAttributeBase
    {
        public string AssetPath { get; set; }
        public AssetLoadType LoaderTypes { get; set; } = AssetLoadType.Default;
        private PrefabViewFactory m_PrefabViewFactory;

        public BindViewPrefabAttribute(string id) : base(id)
        {
        }

        public override IViewFactory GetViewFactory()
        {
            if (m_PrefabViewFactory == null)
            {
                m_PrefabViewFactory = new PrefabViewFactory(AssetPath, LoaderTypes);
            }
            return m_PrefabViewFactory;
        }
    }
}
#endif