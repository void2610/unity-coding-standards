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

        internal long FileId { get; }

        private readonly UnityAsset _asset;

        internal ComponentNode(UnityAsset asset, GameObjectNode owner, string typeName, long fileId, AssetObject source) : base(source)
        {
            _asset = asset;
            Owner = owner;
            TypeName = typeName;
            FileId = fileId;
        }

        /// <summary>フィールドが指している、同じファイルの中の部品。指していなければ null</summary>
        public ComponentNode? GetComponent(string propertyPath) => Source.GetReference(propertyPath) is { Guid: null } reference ? _asset.FindComponent(reference) : null;
    }
}
