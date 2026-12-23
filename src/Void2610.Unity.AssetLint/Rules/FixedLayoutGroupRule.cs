using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 数の決まった並びに LayoutGroup を使わず、位置を数値で置く。実行時に増える並びと、文字の長さで大きさが変わる並びには使ってよい
    /// </summary>
    public sealed class FixedLayoutGroupRule : AssetRule
    {
        private const string FITTER = "ContentSizeFitter";
        private const string TEXT = "TextMeshProUGUI";

        public override string Id => "VUA6031";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var layout in asset.FindComponents(LayoutDriver.Groups).Where(layout => !layout.IsNested))
            {
                var children = layout.Owner.Children.Where(child => child.Find("LayoutElement")?.Get("m_IgnoreLayout") != "1").ToList();
                // 隠れている子があれば、出し入れで詰め直すための並び
                if (children.Count == 0 || children.Exists(child => !child.IsActive) || IsFilledAtRuntime(asset, layout.Owner) || FollowsText(layout, children)) continue;

                yield return AssetDiagnostic.At(layout, $"'{layout.Owner.Name}' の子は {children.Count} つに決まっています。{layout.TypeName} を外し、位置を数値で置いてください", "m_Script");
            }
        }

        // 複製する部品が、この入れ物を指している
        private static bool IsFilledAtRuntime(UnityAsset asset, GameObjectNode container)
        {
            return asset.FindComponents().Any(component => component.Script is { } script && script.InstantiatedFields.Any() && script.SerializedFields.Any(field => component.GetObject(field) == container));
        }

        private static bool FollowsText(ComponentNode layout, List<GameObjectNode> children)
        {
            if (layout.Owner.Has(FITTER)) return true;

            var controlsSize = layout.Get("m_ChildControlWidth") == "1" || layout.Get("m_ChildControlHeight") == "1";
            // 子が中身を並べる入れ物なら、その中の文字の長さで子の大きさが変わる
            return children.Exists(child => child.Has(FITTER) || child.Has(LayoutDriver.Groups) && child.SelfAndDescendants.Any(node => node.Has(TEXT)) || controlsSize && child.Has(TEXT) && !HasOwnSize(child));
        }

        // LayoutElement で大きさを決めていれば、文字の長さに左右されない
        private static bool HasOwnSize(GameObjectNode node) => node.Find("LayoutElement") is { } element && (element.GetFloat("m_PreferredWidth") >= 0f || element.GetFloat("m_FlexibleWidth") >= 0f);
    }
}
