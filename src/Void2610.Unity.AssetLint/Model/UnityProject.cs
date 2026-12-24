using System.Globalization;
using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 調べるプロジェクト。GUID や名前から、ファイル・スクリプト・画像を引く
    /// </summary>
    public sealed partial class UnityProject
    {
        // GUID で引く相手。ほかの種類の .meta まで読むと、起動が遅くなる
        private static readonly string[] IndexedExtensions = { ".cs", ".prefab", ".asset", ".png", ".psd", ".jpg" };

        /// <summary>調べる .prefab と .unity。プロジェクトの根からのパスで、区切りは /</summary>
        public IReadOnlyList<string> AssetPaths { get; }

        private readonly string _root;
        private readonly Dictionary<string, string> _pathByGuid = new();
        private readonly Dictionary<string, string> _guidByPath = new();
        private readonly Dictionary<string, string> _scriptByTypeName = new();
        private readonly Dictionary<string, UnityAsset> _assets = new();
        private readonly Dictionary<string, ScriptInfo> _scripts = new();
        private readonly Dictionary<UnityReference, Vector2?> _spriteSizes = new();

        public UnityProject(string root)
        {
            _root = root;
            var files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).ToHashSet();
            AssetPaths = files.Where(path => HasExtension(path, ".prefab") || HasExtension(path, ".unity")).Order(StringComparer.Ordinal).ToList();
            foreach (var meta in files.Where(path => HasExtension(path, ".meta")))
            {
                var path = meta[..^".meta".Length];
                // 本体が消えて .meta だけが残っていることがある
                if (!files.Contains(path) || !Array.Exists(IndexedExtensions, extension => HasExtension(path, extension)) || FindGuid(meta) is not { } guid) continue;

                _pathByGuid[guid] = path;
                _guidByPath[path] = guid;
                if (HasExtension(path, ".cs")) _scriptByTypeName[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        // 分けた画像 1 枚の範囲と、参照に使う ID
        [GeneratedRegex(@"    rect:\s+serializedVersion: 2\s+x: \S+\s+y: \S+\s+width: (\S+)\s+height: (\S+)(?:(?!\n    - ).)*?\n      internalID: (-?\d+)", RegexOptions.Singleline)]
        private static partial Regex SpritePattern();

        private static bool HasExtension(string path, string extension) => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase);

        public UnityAsset Load(string path)
        {
            if (!_assets.TryGetValue(path, out var asset)) _assets[path] = asset = new UnityAsset(path, Read(path), this);
            return asset;
        }

        internal string? FindAssetName(UnityReference reference) => Path.GetFileNameWithoutExtension(FindPath(reference.Guid));

        internal UnityAsset? FindPrefab(string? guid) => FindPath(guid) is { } path && HasExtension(path, ".prefab") ? Load(path) : null;

        /// <summary>Prefab の部品を、その Prefab を置いたすべてのファイルから探す</summary>
        internal IEnumerable<ComponentNode> FindPlaced(string prefabPath, long sourceId) => _guidByPath.TryGetValue(prefabPath, out var guid) ? AssetPaths.Select(Load).SelectMany(asset => asset.FindPlaced(guid, sourceId)) : Enumerable.Empty<ComponentNode>();

        /// <summary>型の名前からスクリプトを探す。プロジェクトの外の型なら null</summary>
        internal ScriptInfo? FindScript(string typeName) => _scriptByTypeName.TryGetValue(typeName, out var path) ? LoadScript(path) : null;

        internal ScriptInfo? LoadScript(UnityReference reference) => FindPath(reference.Guid) is { } path && HasExtension(path, ".cs") ? LoadScript(path) : null;

        /// <summary>部品の型の名前。自作の部品は、スクリプトのファイル名から引く</summary>
        internal string GetTypeName(AssetObject source)
        {
            var name = ComponentTypes.NameOf(source.ClassId);
            if (name != ComponentTypes.SCRIPT || source.GetReference("m_Script") is not { Guid: { } guid }) return name;

            return ComponentTypes.NameOfPackageScript(guid) ?? Path.GetFileNameWithoutExtension(FindPath(guid)) ?? name;
        }

        /// <summary>スプライトの縦横のピクセル数。Unity に付属の画像や、読めない形式なら null</summary>
        internal Vector2? FindSpriteSize(UnityReference sprite)
        {
            if (!_spriteSizes.TryGetValue(sprite, out var size)) _spriteSizes[sprite] = size = ReadSpriteSize(sprite);
            return size;
        }

        private Vector2? ReadSpriteSize(UnityReference sprite)
        {
            if (FindPath(sprite.Guid) is not { } path) return null;

            var meta = Read(path + ".meta");
            // 1 枚の画像として取り込んでいれば、.meta に分けた範囲が残っていても使われない
            if (meta.Contains("\n  spriteMode: 1\n")) return ImageSizeReader.Read(Path.Combine(_root, path));

            var match = SpritePattern().Matches(meta).FirstOrDefault(match => match.Groups[3].Value == sprite.FileId.ToString(CultureInfo.InvariantCulture));
            return match != null ? new Vector2(float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)) : null;
        }

        private ScriptInfo LoadScript(string path)
        {
            if (!_scripts.TryGetValue(path, out var script)) _scripts[path] = script = new ScriptInfo(path, Read(path), this);
            return script;
        }

        // GUID は 2 行目に書かれている。画像の .meta は長いので、全部は読まない
        private string? FindGuid(string meta) => File.ReadLines(Path.Combine(_root, meta)).Skip(1).Select(line => line.StartsWith("guid: ", StringComparison.Ordinal) ? line["guid: ".Length..].Trim() : null).FirstOrDefault();

        private string? FindPath(string? guid) => guid != null ? _pathByGuid.GetValueOrDefault(guid) : null;

        private string Read(string path) => File.ReadAllText(Path.Combine(_root, path));
    }
}
