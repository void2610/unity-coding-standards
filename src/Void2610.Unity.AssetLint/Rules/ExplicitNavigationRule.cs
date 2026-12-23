using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 十字キーの移動先を、手で配線しない (Navigation の Explicit)。移動先は arinn が位置と C# の宣言から決めるので、配線は使われずに残る
    /// </summary>
    public sealed class ExplicitNavigationRule : AssetRule
    {
        private const string MODE = "m_Navigation.m_Mode";
        private const string EXPLICIT = "4";

        public override string Id => "VUA6018";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var selectable in asset.FindComponents().Where(component => component.Declares(MODE) && component.Get(MODE) == EXPLICIT))
                yield return AssetDiagnostic.At(selectable, $"'{selectable.Owner.Name}' の Navigation が Explicit です。Automatic に戻し、移動先は arinn の宣言で決めてください", MODE);
        }
    }
}
