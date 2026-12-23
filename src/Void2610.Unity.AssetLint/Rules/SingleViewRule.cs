using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 1 つの Prefab に View は 1 つ。中の View は別の Prefab に分けて入れ子にする
    /// </summary>
    public sealed class SingleViewRule : AssetRule
    {
        public override string Id => "VUA6030";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            // 残す 1 つは、根にあって Prefab と同じ名前のもの
            var name = Path.GetFileNameWithoutExtension(asset.Path);
            var views = asset.FindComponents().Where(component => !component.IsNested && ViewNames.IsView(component)).OrderByDescending(view => view.TypeName == name).ThenByDescending(view => view.Owner.IsRoot);
            foreach (var view in views.Skip(1)) yield return AssetDiagnostic.At(view, $"Prefab '{name}' の中に、別の View '{view.TypeName}' があります。別の Prefab に分けて入れ子にしてください", "m_Script");
        }
    }
}
