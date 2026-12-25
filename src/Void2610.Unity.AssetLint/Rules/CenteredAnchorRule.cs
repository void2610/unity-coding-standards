using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// アンカーは中央に置き、大きさは数値で決める。伸ばしたり端に寄せたりすると、親の大きさをたどらないと位置も大きさも分からない
    /// </summary>
    public sealed class CenteredAnchorRule : AssetRule
    {
        private const string MIN = "m_AnchorMin";
        private const string MAX = "m_AnchorMax";

        public override string Id => "VUA6001";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var rect in asset.FindComponents(ComponentTypes.RECT_TRANSFORM))
            {
                if (!rect.Introduces(MIN, MAX) || LayoutDriver.IsDriven(rect)) continue;
                if (rect.GetVector2(MIN) is not { } min || rect.GetVector2(MAX) is not { } max || min == Vector2.Center && max == Vector2.Center) continue;

                var problem = min == max ? $"{min} に寄っています" : $"{min} から {max} へ伸びています";
                yield return AssetDiagnostic.At(rect, $"'{rect.Owner.Name}' のアンカーが{problem}。中央 (0.5, 0.5) に置き、大きさは sizeDelta で決めてください", MIN, MAX);
            }
        }
    }
}
