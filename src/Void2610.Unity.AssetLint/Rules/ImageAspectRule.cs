using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 画像の縦横比を変えない。大きさは枠で決め、枠と画像の縦横比が合わなければ Preserve Aspect を使う
    /// </summary>
    public sealed class ImageAspectRule : AssetRule
    {
        private const string SPRITE = "m_Sprite";
        private const string SIZE = "m_SizeDelta";
        private const string SCALE = "m_LocalScale";
        // 端数の丸めで出る差は見逃す
        private const float TOLERANCE = 0.05f;

        public override string Id => "VUA6006";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var image in asset.FindComponents("Image"))
            {
                if (image.Owner.Find(ComponentTypes.RECT_TRANSFORM) is not { } rect) continue;

                // 絵と枠のどちらかをこのファイルで決めていれば、縦横比はこのファイルの責任になる
                var declaresFrame = rect.Declares(SIZE, SCALE, "m_AnchorMin", "m_AnchorMax");
                if (!declaresFrame && !image.Declares(SPRITE, "m_Type", "m_PreserveAspect")) continue;
                if (image.GetSprite(SPRITE) is not { } sprite || !IsStretched(image, sprite) || RectGeometry.Of(rect) is not { Area: > 0f } frame) continue;

                var ratio = frame.Size.X / frame.Size.Y / (sprite.Size.X / sprite.Size.Y);
                if (Math.Max(ratio, 1f / ratio) <= 1f + TOLERANCE) continue;

                var message = $"'{image.Owner.Name}' の画像の縦横比が変わっています (枠 {frame.Size.X:0}×{frame.Size.Y:0}、画像 {sprite.Size.X:0}×{sprite.Size.Y:0})。枠を画像の比に合わせるか、Preserve Aspect を使ってください";
                yield return declaresFrame ? AssetDiagnostic.At(rect, message, SIZE, SCALE) : AssetDiagnostic.At(image, message, SPRITE);
            }
        }

        // Simple と Filled は枠いっぱいに引き伸ばす。Sliced も、枠線の無い画像なら同じ。Tiled は並べるだけなので対象外
        private static bool IsStretched(ComponentNode image, SpriteInfo sprite) => image.Get("m_PreserveAspect") != "1" && image.Get("m_Type") switch
        {
            "0" or "3" => true,
            "1" => !sprite.HasBorder,
            _ => false,
        };
    }
}
