using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 調べるプロジェクト。GUID からファイルやスクリプトの名前を引く
    /// </summary>
    public sealed partial class UnityProject
    {
        /// <summary>プロジェクトの根からのパス。区切りは /</summary>
        public IReadOnlyList<string> AssetPaths { get; }

        private readonly string _root;
        private readonly Dictionary<string, string> _pathByGuid = new();
        private readonly Dictionary<string, UnityAsset> _assets = new();

        public UnityProject(string root)
        {
            _root = root;
            var files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*", SearchOption.AllDirectories).Select(ToRelativePath).ToList();
            AssetPaths = files.Where(IsAsset).Order(StringComparer.Ordinal).ToList();
            foreach (var meta in files.Where(path => path.EndsWith(".cs.meta", StringComparison.Ordinal) || path.EndsWith(".prefab.meta", StringComparison.Ordinal)))
            {
                var guid = GuidPattern().Match(File.ReadAllText(Path.Combine(root, meta)));
                if (guid.Success) _pathByGuid[guid.Groups[1].Value] = meta[..^".meta".Length];
            }
        }

        [GeneratedRegex(@"^guid: (\w+)", RegexOptions.Multiline)]
        private static partial Regex GuidPattern();

        public UnityAsset Load(string path)
        {
            if (!_assets.TryGetValue(path, out var asset)) _assets[path] = asset = new UnityAsset(path, File.ReadAllText(Path.Combine(_root, path)), this);
            return asset;
        }

        internal string? FindScriptName(string guid) => _pathByGuid.TryGetValue(guid, out var path) && path.EndsWith(".cs", StringComparison.Ordinal) ? Path.GetFileNameWithoutExtension(path) : null;

        internal IPropertySource? FindOriginal(UnityReference reference) => LoadByGuid(reference.Guid)?.Find(reference.FileId);

        internal RectTransformNode? FindRectTransform(UnityReference reference) => LoadByGuid(reference.Guid)?.RectTransforms.FirstOrDefault(node => node.FileId == reference.FileId);

        internal GameObjectNode? FindOwner(UnityReference component) => LoadByGuid(component.Guid)?.FindOwner(component.FileId);

        private static bool IsAsset(string path) => path.EndsWith(".prefab", StringComparison.Ordinal) || path.EndsWith(".unity", StringComparison.Ordinal);

        private UnityAsset? LoadByGuid(string? guid) => guid != null && _pathByGuid.TryGetValue(guid, out var path) && IsAsset(path) ? Load(path) : null;

        private string ToRelativePath(string path) => Path.GetRelativePath(_root, path).Replace('\\', '/');
    }
}
