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
        // これより濃い画像の後ろにある文字は読めない
        private const float OPAQUE_ALPHA = 0.8f;

        private static readonly string[] Placement = { "m_AnchoredPosition", "m_SizeDelta" };
        private static readonly string[] InputFields = { "TMP_InputField", "InputField" };

        public override string Id => "VUA6026";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // シーンには、同時には出ない画面が重ねて置いてある
            if (!asset.IsPrefab) yield break;

            // 隠した状態で保存してあるものは、ほかと同時に出るとは限らない
            var graphics = asset.Roots.SelectMany(root => root.SelfAndDescendants).Where(IsShown).Select(node => (Node: node, Rect: node.Find(ComponentTypes.RECT_TRANSFORM) is { } rect ? RectGeometry.Of(rect) : null)).Where(graphic => graphic.Rect is { Area: > 0f }).ToList();
            for (var i = 0; i < graphics.Count; i++)
            {
                var (node, rect) = graphics[i];
                if (!node.Has(ComponentTypes.Texts)) continue;

                for (var j = i + 1; j < graphics.Count; j++)
                {
                    var (other, otherRect) = graphics[j];
                    if (!other.Has(ComponentTypes.Texts) || (FindPlacement(node, other) ?? FindPlacement(other, node)) is not { } placement || IsInputPair(node, other)) continue;
                    if (rect!.Value.Intersect(otherRect!.Value) is not { } common || common.Area <= TOLERANCE * Math.Min(rect.Value.Area, otherRect.Value.Area)) continue;
                    if (graphics.Skip(i + 1).Take(j - i - 1).Any(between => IsOpaque(between.Node) && common.OverflowFrom(between.Rect!.Value) <= 0f)) continue;

                    yield return new AssetDiagnostic(placement.LineOf(Placement), node.Name, $"文字 '{node.Name}' と '{other.Name}' の枠が重なっています");
                }
            }
        }

        private static bool IsShown(GameObjectNode node) => node.Ancestors.Prepend(node).All(ancestor => ancestor.IsActive);

        private static bool IsOpaque(GameObjectNode node) => node.Find("Image") is { } image && image.GetFloat("m_Color.a") >= OPAQUE_ALPHA;

        // 入力欄の文字と、空のときだけ出る案内。どちらか片方しか出ない
        private static bool IsInputPair(GameObjectNode node, GameObjectNode other)
        {
            return node.Ancestors.SelectMany(ancestor => ancestor.Components).Where(component => InputFields.Contains(component.TypeName))
                .Any(input => new[] { input.GetObject("m_TextComponent"), input.GetObject("m_Placeholder") }.ToHashSet().SetEquals(new[] { node, other }));
        }

        // other との位置関係を、このファイルで決めている部品。無ければ元の Prefab の中で決まっているので、そちらの側で見る
        private static ComponentNode? FindPlacement(GameObjectNode node, GameObjectNode other) =>
            node.Ancestors.Prepend(node).Except(other.Ancestors.Prepend(other)).Select(ancestor => ancestor.Find(ComponentTypes.RECT_TRANSFORM)).FirstOrDefault(rect => rect?.Declares(Placement) == true);
    }
}
