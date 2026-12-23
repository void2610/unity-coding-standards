using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// UI の Prefab の根は等倍で保存する。0 のままだと置いても見えず、ほかの倍率だと中の数値が見た目の大きさと合わない
    /// </summary>
    public sealed class PrefabRootScaleRule : AssetRule
    {
        private const string SCALE = "m_LocalScale";

        public override string Id => "VUA6003";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var rect in asset.FindComponents(ComponentTypes.RECT_TRANSFORM).Where(rect => rect.Owner.IsRoot))
            {
                if (!rect.Declares(SCALE) || rect.GetVector2(SCALE) is not { } scale || scale == Vector2.One || LayoutDriver.Of(rect) != null) continue;

                yield return AssetDiagnostic.At(rect, $"Prefab の根 '{rect.Owner.Name}' の大きさが {scale} 倍です。等倍 (1, 1) にし、大きさは sizeDelta で決めてください", SCALE);
            }
        }
    }
}
