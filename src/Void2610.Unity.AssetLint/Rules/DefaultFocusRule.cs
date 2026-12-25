using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 画面を開いたときに選ぶ部品を、選ばせない設定 (Navigation が None) にしない。共通ボタンの音と拡大はマウス専用の動きになり、選ばれているのに見た目が元へ戻る
    /// </summary>
    public sealed class DefaultFocusRule : AssetRule
    {
        // arinn の WindowBase が持つフィールド
        private const string DEFAULT_FOCUS = "defaultFocusElement";

        public override string Id => "VUA6039";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var window in asset.FindComponents())
            {
                // 画面いっぱいの受け皿は、選んでも見た目が変わらない
                if (window.GetComponent(DEFAULT_FOCUS) is not { } focus || !Selectables.IsSelectable(focus) || Selectables.CanBeSelected(focus) || RectGeometry.FillsScreen(focus.Owner)) continue;
                if (!window.Declares(DEFAULT_FOCUS) && !focus.Declares(Selectables.NAVIGATION)) continue;

                yield return AssetDiagnostic.At(focus, $"'{focus.Owner.Name}' は画面を開いたときに選ばれるのに、Navigation が None です。Automatic にしてください", Selectables.NAVIGATION);
            }
        }
    }
}
