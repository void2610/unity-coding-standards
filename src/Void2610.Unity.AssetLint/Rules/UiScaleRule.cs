using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// UI の大きさを倍率で決めない。インスペクターの数値と見た目の大きさが合わなくなる。根は VUA6003 が見る
    /// </summary>
    public sealed class UiScaleRule : AssetRule
    {
        private const string SCALE = "m_LocalScale";
        private const float TOLERANCE = 0.001f;

        public override string Id => "VUA6044";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // Canvas の倍率は、描く先の大きさから決まる
            foreach (var rect in asset.FindComponents(ComponentTypes.RECT_TRANSFORM).Where(rect => rect.Declares(SCALE) && !(asset.IsPrefab && rect.Owner.IsRoot) && !rect.Owner.Has(ComponentTypes.CANVAS)))
            {
                if (rect.GetVector2(SCALE) is { } scale && !(IsWhole(scale.X) && IsWhole(scale.Y))) yield return AssetDiagnostic.At(rect, $"'{rect.Owner.Name}' の大きさを、倍率 {scale} で決めています。等倍 (1, 1) にし、sizeDelta や文字の大きさで決めてください", SCALE);
            }
        }

        // 左右や上下の反転は、倍率でしか表せない
        private static bool IsWhole(float scale) => Math.Abs(Math.Abs(scale) - 1f) < TOLERANCE;
    }
}
