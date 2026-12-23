using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 見せるだけの画像と文字は Raycast Target を切る。付いたままだと、後ろの部品がクリックを受け取れない
    /// </summary>
    public sealed class RaycastTargetRule : AssetRule
    {
        private const string RAYCAST_TARGET = "m_RaycastTarget";

        public override string Id => "VUA6024";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var graphic in asset.FindComponents().Where(component => component.Declares(RAYCAST_TARGET) && component.Get(RAYCAST_TARGET) == "1"))
            {
                // 子の画像が受けたクリックは親へ上がるので、祖先のどれかが受けるなら意味がある
                if (graphic.Owner.Ancestors.Prepend(graphic.Owner).SelectMany(node => node.Components).Any(PointerInput.IsReceiver)) continue;

                yield return AssetDiagnostic.At(graphic, $"'{graphic.Owner.Name}' は操作を受けないのに Raycast Target が有効です。切ってください", RAYCAST_TARGET);
            }
        }
    }
}
