using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ボタンの効果音と選択の演出は、パッドにも効く SelectableSe と SelectableTween で付ける。ButtonSe はマウスにしか効かない
    /// </summary>
    public sealed class ButtonFeedbackRule : AssetRule
    {
        private static readonly string[] Required = { "SelectableSe", "SelectableTween" };

        public override string Id => "VUA6008";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var button in asset.FindComponents("Button").Where(button => !button.IsNested))
            {
                var missing = Required.Where(typeName => !button.Owner.Has(typeName)).ToList();
                if (missing.Count > 0) yield return AssetDiagnostic.At(button.Owner, $"ボタン '{button.Owner.Name}' に {string.Join(" と ", missing)} がありません");
            }
            foreach (var se in asset.FindComponents("ButtonSe").Where(se => !se.IsNested))
                yield return AssetDiagnostic.At(se.Owner, $"'{se.Owner.Name}' の ButtonSe はマウスにしか効きません。SelectableSe を使ってください");
        }
    }
}
