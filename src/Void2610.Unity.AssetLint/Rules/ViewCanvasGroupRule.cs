using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 出し入れする View は、Prefab の根に CanvasGroup を付けて透明度で切り替える
    /// </summary>
    public sealed class ViewCanvasGroupRule : AssetRule
    {
        private static readonly string[] Methods = { "Show", "Hide", "ShowAsync", "HideAsync" };

        public override string Id => "VUA6012";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var root in asset.Roots.Where(root => root.Has(ComponentTypes.RECT_TRANSFORM) && !root.Has("CanvasGroup")))
            {
                var view = root.Components.FirstOrDefault(component => component is { IsNested: false, Script: { } script } && ViewNames.IsView(component) && script.HasPublicMethod(Methods));
                if (view != null) yield return AssetDiagnostic.At(root, $"{view.TypeName} は出し入れする View ですが、Prefab の根 '{root.Name}' に CanvasGroup がありません");
            }
        }
    }
}
