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

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var rect in asset.RectTransforms)
            {
                // Canvas の倍率は、描く先の大きさから Unity が決める
                if (!rect.IsAssetRoot || rect.DrivenBy != null || !rect.Declares(SCALE) || rect.GetVector2(SCALE) is not { } scale || scale == Vector2.One) continue;

                yield return new AssetDiagnostic(rect.Line, rect.Name, $"Prefab の根 '{rect.Name}' の大きさが {scale} 倍です。等倍 (1, 1) にし、大きさは sizeDelta で決めてください");
            }
        }
    }
}
