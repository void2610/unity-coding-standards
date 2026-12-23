using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Prefab の名前を、根に付けた View と同じにする。片方を見つければ、もう片方も名前で開ける
    /// </summary>
    public sealed class ViewNameRule : AssetRule
    {
        public override string Id => "VUA6029";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            var name = Path.GetFileNameWithoutExtension(asset.Path);
            foreach (var root in asset.Roots)
            {
                var views = root.Components.Where(component => !component.IsNested && ViewNames.IsView(component)).ToList();
                if (views.Count > 0 && !views.Exists(view => view.TypeName == name)) yield return AssetDiagnostic.At(root, $"Prefab '{name}' と View '{views[0].TypeName}' の名前が違います。Prefab を '{views[0].TypeName}' に改名してください");
            }
        }
    }
}
