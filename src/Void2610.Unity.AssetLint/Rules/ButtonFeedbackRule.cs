using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ボタンの効果音と選択の演出を付け忘れない。パッドで選べるボタンには、選んだときに鳴って動く SelectableSe と SelectableTween を付ける。
    /// Navigation が None のボタンは選ばれないので、マウスで鳴る ButtonSe を付ける
    /// </summary>
    public sealed class ButtonFeedbackRule : AssetRule
    {
        private const string MODE = "m_Navigation.m_Mode";
        private const string TRANSITION = "m_Transition";
        private const string NONE = "0";
        private const string ANIMATION = "3";
        private const string BUTTON_SE = "ButtonSe";

        public override string Id => "VUA6008";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var button in asset.FindComponents("Button").Where(button => !button.IsNested))
            {
                var missing = GetRequired(button).Where(typeName => !button.Owner.Has(typeName)).ToList();
                if (missing.Count > 0) yield return AssetDiagnostic.At(button.Owner, $"ボタン '{button.Owner.Name}' に {string.Join(" と ", missing)} がありません");
            }
            foreach (var se in asset.FindComponents(BUTTON_SE).Where(se => !se.IsNested && se.Owner.Components.Any(IsSelectable)))
                yield return AssetDiagnostic.At(se.Owner, $"'{se.Owner.Name}' の ButtonSe はマウスにしか効きません。SelectableSe を使ってください");
        }

        private static string[] GetRequired(ComponentNode button)
        {
            if (!IsSelectable(button)) return new[] { BUTTON_SE };
            // 選択の動きを Animator で付けていれば、拡大の演出は要らない
            return button.Get(TRANSITION) == ANIMATION ? new[] { "SelectableSe" } : new[] { "SelectableSe", "SelectableTween" };
        }

        // パッドで選べる部品か。Navigation を持たない部品は、選べる部品ではない
        private static bool IsSelectable(ComponentNode component) => component.Get(MODE) is not (null or NONE);
    }
}
