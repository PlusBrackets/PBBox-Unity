#if UNITY_5_3_OR_NEWER
using PBBox.Core.AssetManagement.Unity;

namespace PBBox.Core.AssetManagement
{
    internal partial class PbAssetManager
    {
        //TODO 后续应该用源生成其自动生成注册代码
        partial void RegisterLoaderFactories()
        {
            RegisterLoaderFactory((int)AssetLoadType.Addressable, key => new AddressableAssetLoaderNew(key));
            RegisterLoaderFactory((int)AssetLoadType.Resources, key => new ResourcesAssetLoaderNew(key));
        }
    }
}
#endif