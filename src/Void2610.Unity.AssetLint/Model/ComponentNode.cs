using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// GameObject に付いている部品
    /// </summary>
    public sealed class ComponentNode : AssetNode
    {
        public GameObjectNode Owner { get; }

        /// <summary>型の名前。名前空間は付けない</summary>
        public string TypeName { get; }

        /// <summary>プロジェクトの中にあるスクリプト。Unity やパッケージの部品なら null</summary>
        public ScriptInfo? Script => _script ??= Source.GetReference("m_Script") is { } reference ? _asset.Project.LoadScript(reference) : null;

        internal long FileId { get; }

        private readonly UnityAsset _asset;
        private ScriptInfo? _script;

        internal ComponentNode(UnityAsset asset, GameObjectNode owner, string typeName, long fileId, AssetObject source) : base(source)
        {
            _asset = asset;
            Owner = owner;
            TypeName = typeName;
            FileId = fileId;
        }

        /// <summary>フィールドが指している、同じファイルの中の部品。指していなければ null</summary>
        public ComponentNode? GetComponent(string propertyPath) => GetReference(propertyPath) is { Guid: null } reference ? _asset.FindComponent(reference) : null;

        /// <summary>フィールドが指している、同じファイルの中の GameObject。部品を指していれば、その部品の付いた GameObject</summary>
        public GameObjectNode? GetObject(string propertyPath) => GetReference(propertyPath) is { Guid: null } reference ? _asset.FindComponent(reference)?.Owner ?? _asset.FindGameObject(reference) : null;

        /// <summary>Prefab の中では空の参照が、その Prefab を置いた所すべてで入っているか</summary>
        public bool IsWiredWherePlaced(string propertyPath)
        {
            var placed = _asset.Project.FindPlaced(_asset.Path, FileId).ToList();
            return placed.Count > 0 && placed.TrueForAll(component => component.GetReference(propertyPath) != null || component.IsWiredWherePlaced(propertyPath));
        }

        /// <summary>フィールドが指しているアセットの、拡張子を除いたファイル名。プロジェクトの外のアセットなら null</summary>
        public string? GetAssetName(string propertyPath) => GetReference(propertyPath) is { } reference ? _asset.Project.FindAssetName(reference) : null;

        /// <summary>スプライトのフィールドが指している画像の、縦横のピクセル数。読めなければ null</summary>
        public Vector2? GetSpriteSize(string propertyPath) => GetReference(propertyPath) is { } sprite ? _asset.Project.FindSpriteSize(sprite) : null;
    }
}
