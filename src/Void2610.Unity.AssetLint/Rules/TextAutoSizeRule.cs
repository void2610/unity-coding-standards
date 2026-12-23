using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 文字の自動サイズを使わない。文の長さや言語で大きさが変わり、同じ役割の文字どうしがそろわなくなる
    /// </summary>
    public sealed class TextAutoSizeRule : AssetRule
    {
        private const string AUTO_SIZE = "m_enableAutoSizing";

        public override string Id => "VUA6005";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // この値を持つのは TextMesh Pro の文字だけなので、UI 用か 3D 用かは見分けない
            foreach (var text in asset.GameObjects.SelectMany(node => node.Components).Where(component => component.Get(AUTO_SIZE) == "1" && component.Declares(AUTO_SIZE)))
                yield return AssetDiagnostic.At(text, $"'{text.Owner.Name}' の文字の大きさが自動です。Auto Size を切り、いちばん長い文が収まる大きさを fontSize に決めてください", AUTO_SIZE);
        }
    }
}
