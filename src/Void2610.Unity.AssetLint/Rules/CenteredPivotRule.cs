using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ピボットは中央に置く。要素ごとに基準点が違うと、同じ座標でも見た目の位置が変わる
    /// </summary>
    public sealed class CenteredPivotRule : AssetRule
    {
        private const string PIVOT = "m_Pivot";

        public override string Id => "VUA6002";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var rect in asset.FindComponents(ComponentTypes.RECT_TRANSFORM))
            {
                if (!rect.Introduces(PIVOT) || rect.GetVector2(PIVOT) is not { } pivot || pivot == Vector2.Center || LayoutDriver.IsDriven(rect)) continue;

                yield return AssetDiagnostic.At(rect, $"'{rect.Owner.Name}' のピボットが {pivot} です。中央 (0.5, 0.5) に置いてください", PIVOT);
            }
        }
    }
}
