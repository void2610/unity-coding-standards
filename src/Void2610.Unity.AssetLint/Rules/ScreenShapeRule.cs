using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 画面の形が変わっても、部品を重ねない・枠から出さない・潰さない。アンカーの付け先を間違えると、基準の形ではそろっていても、縦長や横長の画面で崩れる。
    /// 画面の形が変わるプロジェクトだけで見る。確かめる Canvas の大きさを .editorconfig の canvas_sizes に「1920x1200, 2560x1080」のように並べる
    /// </summary>
    public sealed class ScreenShapeRule : AssetRule
    {
        private const string ADVICE = "近い方の端に付けるか、親に合わせて伸ばすアンカーにしてください";
        // 端数の丸めで出る差は見逃す
        private const float TOLERANCE = 1f;

        private static readonly string[] Placement = { "m_AnchorMin", "m_AnchorMax", "m_AnchoredPosition", "m_SizeDelta" };

        public override string Id => "VUA6046";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // 同じ部品を、画面の形の数だけ繰り返し知らせない
            var reported = new HashSet<GameObjectNode>();
            foreach (var canvas in options.GetSizes("canvas_sizes"))
            {
                foreach (var parent in asset.GameObjects.Where(node => node.Children.Count > 0))
                {
                    foreach (var (part, problem) in FindProblems(parent, canvas).Where(found => reported.Add(found.Part)))
                        yield return AssetDiagnostic.At(part.Find(ComponentTypes.RECT_TRANSFORM)!, $"'{part.Name}' は、画面が {canvas.X:0}x{canvas.Y:0} のときに{problem}。{ADVICE}", Placement);
                }
            }
        }

        private static IEnumerable<(GameObjectNode Part, string Problem)> FindProblems(GameObjectNode parent, Vector2 canvas)
        {
            if (Change.Of(parent, canvas) is not { } frame) yield break;

            var parts = parent.Children.Select(child => Change.Of(child, canvas)).OfType<Change>().ToList();
            foreach (var part in parts.Where(part => part.IsPlacedHere))
            {
                if (part.Before.Area > 0f && part.After.Area <= 0f) yield return (part.Node, "潰れて消えます");
                else if (part.After.OverflowFrom(frame.After) is var overflow && overflow > Math.Max(part.Before.OverflowFrom(frame.Before), 0f) + TOLERANCE) yield return (part.Node, $" '{parent.Name}' から {overflow:0} px はみ出します");
            }
            for (var i = 0; i < parts.Count; i++)
            {
                foreach (var other in parts.Skip(i + 1).Where(other => parts[i].IsPlacedHere || other.IsPlacedHere))
                {
                    // 基準の形でも重なっているなら、重ねて置いてある
                    if (parts[i].Before.Intersect(other.Before) is { Area: > 0f } || parts[i].After.Intersect(other.After) is not { } common || Math.Min(common.Size.X, common.Size.Y) <= TOLERANCE) continue;

                    // 大きい方の上に、小さい方が出る
                    var (small, large) = parts[i].After.Area < other.After.Area ? (parts[i], other) : (other, parts[i]);
                    yield return (small.Node, $" '{large.Node.Name}' と重なります");
                }
            }
        }

        // 基準の画面での範囲と、画面の形を変えたときの範囲
        private sealed record Change(GameObjectNode Node, Rect Before, Rect After)
        {
            /// <summary>置き方をこのファイルで決めているか。入れ子の Prefab の中の並びは、元の Prefab の側で見る</summary>
            public bool IsPlacedHere => Node.Find(ComponentTypes.RECT_TRANSFORM)!.Declares(Placement);

            public static Change? Of(GameObjectNode node, Vector2 canvas)
            {
                return node.Find(ComponentTypes.RECT_TRANSFORM) is { } rect && RectGeometry.Of(rect) is { } before && RectGeometry.Of(rect, canvas) is { } after ? new Change(node, before, after) : null;
            }
        }
    }
}
