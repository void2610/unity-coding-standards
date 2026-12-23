using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Prefab は種類ごとのフォルダに分け、Prefabs の直下に置かない。単数形と複数形だけが違うフォルダも作らない
    /// </summary>
    public sealed class PrefabFolderRule : AssetRule
    {
        private const string ROOT = "Assets/Prefabs";

        public override string Id => "VUA6020";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            var folder = GetFolder(asset.Path);
            if (!asset.IsPrefab || !folder.StartsWith(ROOT, StringComparison.Ordinal)) yield break;

            var name = Path.GetFileNameWithoutExtension(asset.Path);
            if (folder == ROOT) yield return new AssetDiagnostic(1, name, $"'{name}' が Prefabs の直下にあります。種類ごとのフォルダに入れてください");

            // フォルダの中の Prefab ごとには出さず、最初の 1 つで知らせる
            var plural = folder + "s";
            if (asset.Project.AssetPaths.First(path => path.StartsWith(folder + "/", StringComparison.Ordinal)) == asset.Path && asset.Project.AssetPaths.Any(path => path.StartsWith(plural + "/", StringComparison.Ordinal)))
                yield return new AssetDiagnostic(1, name, $"フォルダ '{folder}' と '{plural}' の名前が、単数形と複数形だけの違いです。1 つにまとめてください");
        }

        private static string GetFolder(string path) => path[..path.LastIndexOf('/')];
    }
}
