using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 別々の Prefab に、同じ形を手で作らない。部品・子の構成・絵がすべて同じ組を、1 つの Prefab に分けて入れ子にする。同じ Prefab の中の兄弟は VUA6011 が見る
    /// </summary>
    public sealed class SharedShapeRule : ProjectRule
    {
        // 1 つだけのオブジェクトと、絵も自作の部品も無い箱に文字を載せただけの組は、偶然同じ形になりやすい
        private const int MIN_OBJECTS = 2;

        public override string Id => "VUA6042";

        public override IEnumerable<LintResult> Check(UnityProject project)
        {
            var groups = project.AssetPaths.Select(project.Load).Where(asset => asset.IsPrefab).SelectMany(asset => asset.GameObjects.Where(IsHandmade).Select(node => (asset.Path, Node: node))).GroupBy(entry => ObjectShape.WithImages(entry.Node)).Where(group => group.Select(entry => entry.Path).Distinct().Count() > 1).ToList();
            var shared = groups.SelectMany(group => group).Select(entry => entry.Node).ToHashSet();
            foreach (var group in groups)
            {
                var (path, first) = group.First();
                // 親ごと同じ形なら、親の側で知らせる
                if (first.Parent != null && shared.Contains(first.Parent)) continue;

                yield return Report(path, first.LineOf("m_Name"), first.Name, $"'{first.Name}' と同じ形が、{string.Join("・", group.Where(entry => entry.Path != path).Select(entry => $"{Path.GetFileNameWithoutExtension(entry.Path)} の '{entry.Node.Name}'"))} にもあります。1 つの Prefab に分けて入れ子にしてください");
            }
        }

        private static bool IsHandmade(GameObjectNode node)
        {
            var parts = node.SelfAndDescendants.ToList();
            return parts.Count >= MIN_OBJECTS && (parts.Count > MIN_OBJECTS || parts.Exists(IsDistinctive)) && node.Has(ComponentTypes.RECT_TRANSFORM) && !parts.Exists(part => part.IsNested) && node.Parent?.Has(ObjectShape.Widgets) != true;
        }

        private static bool IsDistinctive(GameObjectNode node) => node.Components.Any(component => component.Script != null || component.GetReference("m_Sprite") != null);
    }
}
