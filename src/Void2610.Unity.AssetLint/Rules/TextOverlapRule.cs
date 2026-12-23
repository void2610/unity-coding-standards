using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 同時に出る文字どうしを重ねない
    /// </summary>
    public sealed class TextOverlapRule : AssetRule
    {
        // 行間の余白どうしがかする程度は見逃す
        private const float TOLERANCE = 0.1f;

        private static readonly string[] Placement = { "m_AnchoredPosition", "m_SizeDelta" };

        public override string Id => "VUA6026";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // シーンには、同時には出ない画面が重ねて置いてある
            if (!asset.IsPrefab) yield break;

            var texts = asset.FindComponents("TextMeshProUGUI").Where(text => IsShown(text.Owner)).Select(text => (text.Owner, Rect: text.Owner.Find(ComponentTypes.RECT_TRANSFORM) is { } rect ? RectGeometry.Of(rect) : null)).Where(text => text.Rect is { Area: > 0f }).ToList();
            for (var i = 0; i < texts.Count; i++)
            {
                foreach (var (other, otherRect) in texts.Skip(i + 1))
                {
                    var (node, rect) = texts[i];
                    if (FindPlacement(node) == null && FindPlacement(other) == null) continue;
                    if (rect!.Value.OverlapArea(otherRect!.Value) <= TOLERANCE * Math.Min(rect.Value.Area, otherRect.Value.Area)) continue;

                    yield return new AssetDiagnostic(FindPlacement(node)?.LineOf(Placement) ?? FindPlacement(other)!.LineOf(Placement), node.Name, $"文字 '{node.Name}' と '{other.Name}' の枠が重なっています");
                }
            }
        }

        // 隠した状態で保存してあるものは、ほかと同時に出るとは限らない
        private static bool IsShown(GameObjectNode node) => node.Ancestors.Prepend(node).All(ancestor => ancestor.IsActive);

        // このファイルで位置を決めている、いちばん近い祖先。無ければ入れ子の Prefab の中どうしなので、元の Prefab の側で見る
        private static ComponentNode? FindPlacement(GameObjectNode node) => node.Ancestors.Prepend(node).Where(ancestor => !ancestor.IsRoot).Select(ancestor => ancestor.Find(ComponentTypes.RECT_TRANSFORM)).FirstOrDefault(rect => rect?.Declares(Placement) == true);
    }
}
