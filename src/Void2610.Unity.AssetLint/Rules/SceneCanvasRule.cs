using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// シーンの Canvas は 1 つにする。前後は Canvas を分けずに、並び順で決める
    /// </summary>
    public sealed class SceneCanvasRule : AssetRule
    {
        private const string WORLD_SPACE = "2";

        public override string Id => "VUA6015";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (asset.IsPrefab) yield break;

            // 世界に置く Canvas は画面の UI ではないので数えない
            var canvases = asset.FindComponents(ComponentTypes.CANVAS).Where(canvas => canvas.Get("m_RenderMode") != WORLD_SPACE && !canvas.Owner.Ancestors.Any(ancestor => ancestor.Has(ComponentTypes.CANVAS))).ToList();
            // 元からある Canvas は、いちばん多くの UI を持つもの
            foreach (var canvas in canvases.OrderByDescending(canvas => canvas.Owner.SelfAndDescendants.Count()).Skip(1))
                yield return AssetDiagnostic.At(canvas.Owner, $"シーンに Canvas が {canvases.Count} つあります。'{canvas.Owner.Name}' の中身を、元からある Canvas の下に置いてください");
        }
    }
}
