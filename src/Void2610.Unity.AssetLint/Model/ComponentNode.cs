using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// GameObject に付いている部品
    /// </summary>
    public sealed class ComponentNode : AssetNode
    {
        private const string REFERENCE = ".fileID";

        public GameObjectNode Owner { get; }

        /// <summary>型の名前。名前空間は付けない</summary>
        public string TypeName { get; }

        /// <summary>プロジェクトの中にあるスクリプト。Unity やパッケージの部品なら null</summary>
        public ScriptInfo? Script => _script.Value;

        internal long FileId { get; }

        private readonly UnityAsset _asset;
        private readonly Lazy<ScriptInfo?> _script;

        internal ComponentNode(UnityAsset asset, GameObjectNode owner, string typeName, long fileId, AssetObject source) : base(source)
        {
            _asset = asset;
            Owner = owner;
            TypeName = typeName;
            FileId = fileId;
            _script = new Lazy<ScriptInfo?>(() => source.GetReference("m_Script") is { } reference ? asset.Project.LoadScript(reference) : null);
        }

        /// <summary>そのどれかの型か、それを継承した型か</summary>
        public bool Is(params string[] typeNames) => typeNames.Contains(TypeName) || Script?.IsKindOf(typeNames) == true;

        /// <summary>フィールドが指している、同じファイルの中の部品。指していなければ null</summary>
        public ComponentNode? GetComponent(string propertyPath) => GetReference(propertyPath) is { Guid: null } reference ? _asset.FindComponent(reference) : null;

        /// <summary>フィールドが指している、同じファイルの中の GameObject。部品を指していれば、その部品の付いた GameObject</summary>
        public GameObjectNode? GetObject(string propertyPath) => GetReference(propertyPath) is { Guid: null } reference ? _asset.FindComponent(reference)?.Owner ?? _asset.FindGameObject(reference) : null;

        /// <summary>付いているオブジェクトを、C# が使っているフィールドから指しているか。指していれば、実行時に中身を変えることがある</summary>
        public bool IsWired => _asset.IsWired(Owner);

        /// <summary>C# が使っているフィールドのうち、同じファイルの中を指しているもの</summary>
        internal IEnumerable<UnityReference> ReadWires()
        {
            return Source.Paths.Where(path => path.EndsWith(REFERENCE, StringComparison.Ordinal) && Script?.Uses(path.Split('.')[0]) == true).Select(path => GetReference(path[..^REFERENCE.Length])).OfType<UnityReference>().Where(reference => reference.Guid == null);
        }

        /// <summary>Prefab の中では空の参照が、その Prefab を置いた所すべてで入っているか</summary>
        public bool IsWiredWherePlaced(string propertyPath)
        {
            var placed = _asset.Project.FindPlaced(_asset.Path, FileId).ToList();
            return placed.Count > 0 && placed.TrueForAll(component => component.GetReference(propertyPath) != null || component.IsWiredWherePlaced(propertyPath));
        }

        /// <summary>フィールドが指しているアセットの、拡張子を除いたファイル名。プロジェクトの外のアセットなら null</summary>
        public string? GetAssetName(string propertyPath) => GetReference(propertyPath) is { } reference ? _asset.Project.FindAssetName(reference) : null;

        /// <summary>フィールドが指しているスプライト。読めなければ null</summary>
        public SpriteInfo? GetSprite(string propertyPath) => GetReference(propertyPath) is { } sprite ? _asset.Project.FindSprite(sprite) : null;
    }
}
