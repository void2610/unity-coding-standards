using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 調べるプロジェクト。GUID や名前から、ファイル・スクリプト・画像を引く
    /// </summary>
    public sealed class UnityProject
    {
        /// <summary>画像ファイルの拡張子</summary>
        internal static readonly string[] ImageExtensions = { ".png", ".psd", ".jpg" };

        // Unity に組み込みのアセットの GUID は、ほとんどが 0
        private const string BUILT_IN_GUID = "0000000000000000";

        // GUID で引く相手。ほかの種類の .meta まで読むと、起動が遅くなる
        private static readonly string[] IndexedExtensions = ImageExtensions.Concat(new[] { ".cs", ".prefab", ".asset" }).ToArray();

        /// <summary>調べる .prefab と .unity。プロジェクトの根からのパスで、区切りは /</summary>
        public IReadOnlyList<string> AssetPaths { get; }

        /// <summary>訳の表</summary>
        internal StringTables Tables => _tables ??= new StringTables(_root, _files);

        /// <summary>C# の中身</summary>
        internal CodeIndex Code => _code ??= new CodeIndex(FindFiles(".cs").Select(Read));

        // 使うルールは限られるので、要るまで読まない
        private ReferenceIndex References => _references ??= new ReferenceIndex(_root, _files);
        private HashSet<string> Guids => _guids ??= _files.Where(HasBody).Select(FindGuid).OfType<string>().ToHashSet();

        private readonly string _root;
        private readonly HashSet<string> _files;
        private readonly Dictionary<string, string> _pathByGuid = new();
        private readonly Dictionary<string, string> _guidByPath = new();
        private readonly Dictionary<string, string> _scriptByTypeName = new();
        private readonly Dictionary<string, UnityAsset> _assets = new();
        private readonly Dictionary<string, ScriptInfo> _scripts = new();
        private readonly Dictionary<UnityReference, SpriteInfo?> _sprites = new();
        private StringTables? _tables;
        private CodeIndex? _code;
        private ReferenceIndex? _references;
        private HashSet<string>? _guids;

        public UnityProject(string root)
        {
            _root = root;
            _files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).ToHashSet();
            AssetPaths = _files.Where(path => HasExtension(path, ".prefab", ".unity")).Order(StringComparer.Ordinal).ToList();
            foreach (var meta in _files.Where(HasBody))
            {
                var path = BodyOf(meta);
                if (!HasExtension(path, IndexedExtensions) || FindGuid(meta) is not { } guid) continue;

                _pathByGuid[guid] = path;
                _guidByPath[path] = guid;
                if (HasExtension(path, ".cs")) _scriptByTypeName[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        private static bool HasExtension(string path, params string[] extensions) => Array.Exists(extensions, extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

        private static string BodyOf(string meta) => meta[..^".meta".Length];

        public UnityAsset Load(string path)
        {
            if (!_assets.TryGetValue(path, out var asset)) _assets[path] = asset = new UnityAsset(path, Read(path), this);
            return asset;
        }

        /// <summary>ファイルの、ディスク上の場所</summary>
        internal string Locate(string path) => Path.Combine(_root, path);

        /// <summary>その拡張子のファイル。名前の順に返す</summary>
        internal IEnumerable<string> FindFiles(params string[] extensions) => _guidByPath.Keys.Where(path => HasExtension(path, extensions)).Order(StringComparer.Ordinal);

        /// <summary>ほかのアセットから指されているか</summary>
        internal bool IsReferenced(string path) => _guidByPath.TryGetValue(path, out var guid) && References.Contains(guid);

        /// <summary>参照の先のファイルが、プロジェクトにもパッケージにも無いか</summary>
        internal bool IsMissing(UnityReference reference)
        {
            return reference.Guid is { } guid && !_pathByGuid.ContainsKey(guid) && !guid.StartsWith(BUILT_IN_GUID, StringComparison.Ordinal) && !PackageImages.Contains(guid) && !Guids.Contains(guid);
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

        /// <summary>スプライト。Unity に付属の画像や、読めない形式なら null</summary>
        internal SpriteInfo? FindSprite(UnityReference reference)
        {
            if (!_sprites.TryGetValue(reference, out var sprite)) _sprites[reference] = sprite = FindPath(reference.Guid) is { } path ? SpriteReader.Read(Locate(path), reference.FileId) : null;
            return sprite;
        }

        internal ScriptInfo LoadScript(string path)
        {
            if (!_scripts.TryGetValue(path, out var script)) _scripts[path] = script = new ScriptInfo(path, Read(path), this);
            return script;
        }

        // GUID は 2 行目に書かれている。画像の .meta は長いので、全部は読まない
        private string? FindGuid(string meta) => File.ReadLines(Locate(meta)).Skip(1).Select(line => line.StartsWith("guid: ", StringComparison.Ordinal) ? line["guid: ".Length..].Trim() : null).FirstOrDefault();

        // 本体が消えて .meta だけが残っていることがある
        private bool HasBody(string path) => HasExtension(path, ".meta") && _files.Contains(BodyOf(path));

        private string? FindPath(string? guid) => guid != null ? _pathByGuid.GetValueOrDefault(guid) : null;

        private string Read(string path) => File.ReadAllText(Locate(path));
    }
}
