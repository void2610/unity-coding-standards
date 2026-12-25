using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 画像を元の大きさより引き伸ばさない。引き伸ばすとぼやける
    /// </summary>
    public sealed class UpscaledImageRule : AssetRule
    {
        private const string SPRITE = "m_Sprite";
        // 1 割までは、ぼやけが目立たない
        private const float LIMIT = 1.1f;

        public override string Id => "VUA6043";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var image in asset.FindComponents("Image"))
            {
                if (image.Owner.Find(ComponentTypes.RECT_TRANSFORM) is not { } rect || !rect.Declares("m_SizeDelta", "m_LocalScale") && !image.Declares(SPRITE)) continue;
                if (image.GetSprite(SPRITE) is not { } sprite || !Images.FollowsFrame(image, sprite) || RectGeometry.Of(rect) is not { Area: > 0f } frame) continue;

                var (horizontal, vertical) = (frame.Size.X / sprite.Size.X, frame.Size.Y / sprite.Size.Y);
                var ratio = Images.PreservesAspect(image) ? Math.Min(horizontal, vertical) : Math.Max(horizontal, vertical);
                if (ratio > LIMIT) yield return AssetDiagnostic.At(image, $"'{image.Owner.Name}' の画像を、元の {ratio:0.00} 倍に引き伸ばしています (枠 {frame.Size.X:0}×{frame.Size.Y:0}、画像 {sprite.Size.X:0}×{sprite.Size.Y:0})。枠を小さくするか、大きい絵に替えてください");
            }
        }
    }
}
