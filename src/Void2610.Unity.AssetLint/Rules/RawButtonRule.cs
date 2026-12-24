using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 素の Button を置かず、共通ボタンの Prefab を置く。見た目・効果音・選択の演出を、全画面でそろえる。共通ボタンを置くフォルダでは切っておく
    /// </summary>
    public sealed class RawButtonRule : AssetRule
    {
        public override string Id => "VUA6007";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var button in asset.FindComponents().Where(button => !button.IsNested && Selectables.IsButton(button) && !RectGeometry.FillsScreen(button.Owner) && !IsPressableView(button.Owner)))
                yield return AssetDiagnostic.At(button, $"'{button.Owner.Name}' に素の {button.TypeName} が付いています。共通ボタンの Prefab を置いてください");
        }

        // カードや山札のように、View そのものが押せる部品。絵も大きさも部品ごとに決まっている
        private static bool IsPressableView(GameObjectNode node) => node.IsRoot && node.Components.Any(ViewNames.IsView);
    }
}
