using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 押せる部品に、当たり判定のある絵を付ける。Raycast Target の有効な絵が 1 つも無いと、マウスで押せない
    /// </summary>
    public sealed class PressableGraphicRule : AssetRule
    {
        private const string RAYCAST_TARGET = "m_RaycastTarget";

        public override string Id => "VUA6037";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var selectable in asset.FindComponents().Where(Selectables.IsSelectable))
            {
                var parts = selectable.Owner.SelfAndDescendants.SelectMany(node => node.Components).ToList();
                // 入れ子の Prefab なら、当たり判定をこのファイルで切ったときだけ見る
                if (selectable.IsNested && !parts.Exists(part => part.Declares(RAYCAST_TARGET)) || parts.Exists(part => part.Get(RAYCAST_TARGET) == "1")) continue;

                yield return AssetDiagnostic.At(selectable, $"'{selectable.Owner.Name}' に、Raycast Target の有効な絵がありません。マウスで押せるように、押す範囲の絵で有効にしてください");
            }
        }
    }
}
