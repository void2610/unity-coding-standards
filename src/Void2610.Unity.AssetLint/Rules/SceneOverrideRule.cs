using System.Globalization;
using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// シーンに置いた Prefab の、中の値を上書きしない。同じ画面がシーンごとに違う姿になり、Prefab を開いても分からない
    /// </summary>
    public sealed class SceneOverrideRule : AssetRule
    {
        private const float TOLERANCE = 0.001f;

        // TextMesh Pro・スクロール・Unity のインスペクターが、保存のときに自分で書く値
        private static readonly string[] WrittenByUnity = { "m_TextStyleHashCode", "m_fontColor32", "m_Size", "m_LocalEulerAnglesHint", "m_RootOrder" };

        public override string Id => "VUA6041";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (asset.IsPrefab) yield break;

            // 根の位置や大きさは、置く側が決める
            foreach (var node in asset.GameObjects.Where(node => node.IsNested && !node.IsInstanceRoot))
            {
                foreach (var part in node.Components.Where(component => component.TypeName != ComponentTypes.RECT_TRANSFORM || !LayoutDriver.IsDriven(component)).Prepend<AssetNode>(node))
                {
                    var paths = part.DeclaredPaths.Where(path => !IsWrittenByUnity(node, path.Split('.')[0]) && !PointsToScene(part, path) && !IsSame(part.Get(path), part.GetOriginal(path))).ToList();
                    if (paths.Count > 0) yield return new AssetDiagnostic(part.LineOf(paths.ToArray()), node.Name, $"'{node.Name}' の {string.Join("、", paths.Select(path => path.Split('.')[0]).Distinct())} を、シーンで上書きしています。Prefab の側で決めてください");
                }
            }
        }

        // 中身に合わせて伸び縮みする枠の大きさは、ContentSizeFitter が書く
        private static bool IsWrittenByUnity(GameObjectNode node, string name) => WrittenByUnity.Contains(name) || name == "m_SizeDelta" && node.Has("ContentSizeFitter");

        // シーンの物は Prefab から指せないので、配線はシーンで行う
        private static bool PointsToScene(AssetNode part, string path)
        {
            var field = path.EndsWith(".fileID", StringComparison.Ordinal) ? path[..^".fileID".Length] : path;
            return part.GetReference(field) is { Guid: null };
        }

        private static bool IsSame(string? value, string? original)
        {
            return value == original || float.TryParse(value, CultureInfo.InvariantCulture, out var a) && float.TryParse(original, CultureInfo.InvariantCulture, out var b) && Math.Abs(a - b) < TOLERANCE;
        }
    }
}
