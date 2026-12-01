namespace PBBox.Core.AssetManagement
{
    internal sealed partial class AssetManager
    {
        //TODO 应该由代码生成
        partial void RegisterDefaultUnloadStrategy()
        {
            SetUnloadStrategy(PBBoxSettings.AssetManagerDefaultUnloadStrategy);
        }
    }
}