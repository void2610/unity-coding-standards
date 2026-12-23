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
            foreach (var button in asset.FindComponents("Button").Where(button => !button.IsNested))
                yield return AssetDiagnostic.At(button.Owner, $"'{button.Owner.Name}' に素の Button が付いています。共通ボタンの Prefab を置いてください");
        }
    }
}
