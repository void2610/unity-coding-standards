using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 同じ形の兄弟を手で複製しない。1 つの Prefab にして並べると、直すときに 1 か所で済む
    /// </summary>
    public sealed class RepeatedSiblingsRule : AssetRule
    {
        // 1 つだけのオブジェクトは、偶然同じ形になりやすい
        private const int MIN_OBJECTS = 2;

        // つまみや埋まる部分のように、標準の部品が中に持つ決まった形は数えない
        private static readonly string[] Widgets = { "Slider", "Scrollbar", "ScrollRect", "Toggle", "TMP_InputField", "TMP_Dropdown" };

        public override string Id => "VUA6011";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var parent in asset.GameObjects.Where(node => !node.Has(Widgets)))
            {
                var groups = parent.Children.Where(child => !child.IsNested && child.SelfAndDescendants.Count() >= MIN_OBJECTS && !IsContainer(child)).GroupBy(GetShape);
                foreach (var siblings in groups.Select(group => group.ToList()).Where(siblings => siblings.Count > 1))
                    yield return AssetDiagnostic.At(siblings[0], $"{string.Join("・", siblings.Select(node => $"'{node.Name}'"))} が同じ形です。1 つの Prefab にして並べてください");
            }
        }

        // 入れ子の Prefab を並べるだけの入れ物。複製しているのは、もう 1 つの Prefab になっている
        private static bool IsContainer(GameObjectNode node) => node.Components.All(component => component.TypeName == ComponentTypes.RECT_TRANSFORM) && node.Children.All(child => child.IsNested);

        // 部品の種類と、子の形
        private static string GetShape(GameObjectNode node) => $"{string.Join('+', node.Components.Select(component => component.TypeName).Order(StringComparer.Ordinal))}({string.Join(',', node.Children.Select(GetShape))})";
    }
}
