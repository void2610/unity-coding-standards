using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// CanvasScaler は 1920×1080 を基準に画面へ合わせる。基準が違うと、同じ数値でも画面ごとに大きさが変わる
    /// </summary>
    public sealed class CanvasScalerRule : AssetRule
    {
        private const string MODE = "m_UiScaleMode";
        private const string RESOLUTION = "m_ReferenceResolution";
        private const string SCALE_WITH_SCREEN_SIZE = "1";

        private static readonly Vector2 Reference = new(1920f, 1080f);

        public override string Id => "VUA6016";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var scaler in asset.FindComponents("CanvasScaler").Where(scaler => scaler.Declares(MODE, RESOLUTION)))
            {
                if (scaler.Get(MODE) == SCALE_WITH_SCREEN_SIZE && scaler.GetVector2(RESOLUTION) == Reference) continue;

                yield return AssetDiagnostic.At(scaler, $"'{scaler.Owner.Name}' の CanvasScaler を Scale With Screen Size、{Reference.X}×{Reference.Y} にしてください", MODE, RESOLUTION);
            }
        }
    }
}
