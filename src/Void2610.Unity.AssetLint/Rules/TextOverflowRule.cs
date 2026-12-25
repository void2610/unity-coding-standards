using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 文字の枠を、下に敷いた画像からはみ出させない
    /// </summary>
    public sealed class TextOverflowRule : AssetRule
    {
        private const float TOLERANCE = 8f;

        public override string Id => "VUA6027";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var text in asset.FindComponents(ComponentTypes.Texts))
            {
                if (text.Owner.Find(ComponentTypes.RECT_TRANSFORM) is not { } rect || !rect.Declares("m_AnchoredPosition", "m_SizeDelta") || RectGeometry.Of(rect) is not { Area: > 0f } range) continue;

                var back = text.Owner.Ancestors.FirstOrDefault(ancestor => ancestor.Find("Image") is { } image && image.GetFloat("m_Color.a") > 0f);
                if (back?.Find(ComponentTypes.RECT_TRANSFORM) is not { } backRect || RectGeometry.Of(backRect) is not { } frame || range.OverflowFrom(frame) is not (> TOLERANCE and var overflow)) continue;

                yield return AssetDiagnostic.At(rect, $"文字 '{text.Owner.Name}' の枠が、下の画像 '{back.Name}' から {overflow:0} px はみ出しています", "m_AnchoredPosition", "m_SizeDelta");
            }
        }
    }
}
