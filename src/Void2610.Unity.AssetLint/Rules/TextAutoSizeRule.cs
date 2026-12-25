using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 文字の自動サイズを使わない。文の長さや言語で大きさが変わり、同じ役割の文字どうしがそろわなくなる
    /// </summary>
    public sealed class TextAutoSizeRule : AssetRule
    {
        // TextMesh Pro の Auto Size と、uGUI に元からある文字の Best Fit
        private static readonly string[] AutoSizes = { "m_enableAutoSizing", "m_FontData.m_BestFit" };

        public override string Id => "VUA6005";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // この値を持つのは文字だけなので、UI 用か 3D 用かは見分けない
            foreach (var text in asset.FindComponents())
            {
                foreach (var field in AutoSizes.Where(field => text.Get(field) == "1" && text.Declares(field)))
                    yield return AssetDiagnostic.At(text, $"'{text.Owner.Name}' の文字の大きさが自動です。Auto Size や Best Fit を切り、いちばん長い文が収まる大きさを文字の大きさに決めてください", field);
            }
        }
    }
}
