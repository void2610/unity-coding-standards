using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 納品された画像に色を重ねない。画像の色は、そのままの色で見せるために決められている
    /// </summary>
    public sealed class TintedSpriteRule : AssetRule
    {
        private const string SPRITE = "m_Sprite";
        private const string COLOR = "m_Color";
        // Unity に付属の画像の GUID は、最後の 16 桁が f か e の後に 0 が続く形
        private const string BUILT_IN = "0000000000000000";
        private const float TOLERANCE = 0.02f;

        public override string Id => "VUA6025";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var image in asset.FindComponents("Image").Where(image => image.Declares(COLOR, SPRITE)))
            {
                if (image.GetReference(SPRITE) is not { Guid: { } guid } || guid.StartsWith(BUILT_IN, StringComparison.Ordinal)) continue;
                // 透明なら、入力を受けるためだけの板
                if (image.GetFloat(COLOR + ".a") == 0f) continue;

                var color = new[] { "r", "g", "b" }.Select(channel => image.GetFloat($"{COLOR}.{channel}") ?? 1f).ToList();
                if (color.TrueForAll(value => value >= 1f - TOLERANCE)) continue;

                yield return AssetDiagnostic.At(image, $"'{image.Owner.Name}' の画像に色 ({string.Join(", ", color.Select(value => value.ToString("0.##")))}) が重なっています。白に戻してください", COLOR, SPRITE);
            }
        }
    }
}
