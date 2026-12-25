using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ボタンの効果音と選択の演出を付け忘れない。パッドで選んだときにも、マウスで指したときにも、同じ音が鳴って同じ動きをするようにする
    /// </summary>
    public sealed class ButtonFeedbackRule : AssetRule
    {
        private const string SE = "SelectableSe";
        private const string TWEEN = "SelectableTween";
        private const string BUTTON_SE = "ButtonSe";
        private const string ANIMATION = "3";
        private const string OWN_COMPONENTS = "feedback_components";

        public override string Id => "VUA6008";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            var own = options.GetNames(OWN_COMPONENTS);
            foreach (var button in asset.FindComponents().Where(button => !button.IsNested && Selectables.IsButton(button) && !RectGeometry.FillsScreen(button.Owner)))
            {
                // 選択の動きを Animator で付けていれば、拡大の演出は要らない
                var shared = button.Get(Selectables.TRANSITION) == ANIMATION ? new[] { SE } : new[] { SE, TWEEN };
                var required = own.Count > 0 ? own : shared;
                var missing = required.Where(typeName => !button.Owner.Has(typeName)).ToList();
                if (missing.Count > 0) yield return AssetDiagnostic.At(button, $"ボタン '{button.Owner.Name}' に {string.Join(" と ", missing)} がありません");
            }
            foreach (var se in asset.FindComponents(BUTTON_SE).Where(se => !se.IsNested && se.Owner.Components.Any(Selectables.IsSelectable)))
                yield return AssetDiagnostic.At(se, $"'{se.Owner.Name}' の音は、ButtonSe ではなく SelectableSe で鳴らしてください。両方あると二重に鳴ります");
        }
    }
}
