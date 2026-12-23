namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// GameObject
    /// </summary>
    public sealed class GameObjectNode : AssetNode
    {
        public string Name => Get("m_Name") ?? "";
        public GameObjectNode? Parent { get; private set; }
        public IReadOnlyList<GameObjectNode> Children => _children;
        public IReadOnlyList<ComponentNode> Components => _components;

        /// <summary>ファイルの根のオブジェクトか</summary>
        public bool IsRoot => Transform?.Source.GetReference("m_Father") == null;

        internal long FileId { get; }
        internal ComponentNode? Transform => Find(ComponentTypes.RECT_TRANSFORM) ?? Find(ComponentTypes.TRANSFORM);

        private readonly List<GameObjectNode> _children = new();
        private readonly List<ComponentNode> _components = new();

        internal GameObjectNode(long fileId, AssetObject source) : base(source) => FileId = fileId;

        public ComponentNode? Find(string typeName) => _components.Find(component => component.TypeName == typeName);

        internal void Add(ComponentNode component) => _components.Add(component);

        internal void SetParent(GameObjectNode parent)
        {
            Parent = parent;
            parent._children.Add(this);
        }

        /// <summary>自分と子孫の、GameObject と部品の ID</summary>
        internal IEnumerable<long> GetIds() => _components.Select(component => component.FileId).Append(FileId).Concat(_children.SelectMany(child => child.GetIds()));
    }
}
