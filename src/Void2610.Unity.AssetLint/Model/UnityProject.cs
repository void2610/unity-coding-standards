using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 調べるプロジェクト。GUID からファイルやスクリプトの名前を引く
    /// </summary>
    public sealed partial class UnityProject
    {
        /// <summary>調べる .prefab と .unity。プロジェクトの根からのパスで、区切りは /</summary>
        public IReadOnlyList<string> AssetPaths { get; }

        private readonly string _root;
        private readonly Dictionary<string, string> _pathByGuid = new();
        private readonly Dictionary<string, UnityAsset> _assets = new();

        public UnityProject(string root)
        {
            _root = root;
            var files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).ToList();
            AssetPaths = files.Where(path => HasExtension(path, ".prefab") || HasExtension(path, ".unity")).Order(StringComparer.Ordinal).ToList();
            foreach (var meta in files.Where(path => HasExtension(path, ".cs.meta") || HasExtension(path, ".prefab.meta")))
            {
                var guid = GuidPattern().Match(File.ReadAllText(Path.Combine(root, meta)));
                if (guid.Success) _pathByGuid[guid.Groups[1].Value] = meta[..^".meta".Length];
            }
        }

        [GeneratedRegex(@"^guid: (\w+)", RegexOptions.Multiline)]
        private static partial Regex GuidPattern();

        private static bool HasExtension(string path, string extension) => path.EndsWith(extension, StringComparison.Ordinal);

        public UnityAsset Load(string path)
        {
            if (!_assets.TryGetValue(path, out var asset)) _assets[path] = asset = new UnityAsset(path, File.ReadAllText(Path.Combine(_root, path)), this);
            return asset;
        }

        internal UnityAsset? FindPrefab(string? guid) => FindPath(guid) is { } path && HasExtension(path, ".prefab") ? Load(path) : null;

        /// <summary>部品の型の名前。自作の部品は、スクリプトのファイル名から引く</summary>
        internal string GetTypeName(AssetObject source)
        {
            var name = ComponentTypes.NameOf(source.ClassId);
            if (name != ComponentTypes.SCRIPT || source.GetReference("m_Script") is not { Guid: { } guid }) return name;

            return ComponentTypes.NameOfPackageScript(guid) ?? Path.GetFileNameWithoutExtension(FindPath(guid)) ?? name;
        }

        private string? FindPath(string? guid) => guid != null ? _pathByGuid.GetValueOrDefault(guid) : null;
    }
}
