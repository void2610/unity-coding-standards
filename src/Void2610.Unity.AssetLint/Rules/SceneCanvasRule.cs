using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// シーンの Canvas は 1 つにする。前後は Canvas を分けずに、並び順で決める
    /// </summary>
    public sealed class SceneCanvasRule : AssetRule
    {
        public override string Id => "VUA6015";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (asset.IsPrefab) yield break;

            var canvases = asset.FindComponents(ComponentTypes.CANVAS).Where(Canvases.IsScreenRoot).ToList();
            // 元からある Canvas は、いちばん多くの UI を持つもの
            foreach (var canvas in canvases.OrderByDescending(canvas => canvas.Owner.SelfAndDescendants.Count()).Skip(1))
                yield return AssetDiagnostic.At(canvas.Owner, $"シーンに Canvas が {canvases.Count} つあります。'{canvas.Owner.Name}' の中身を、元からある Canvas の下に置いてください");
        }
    }
}
