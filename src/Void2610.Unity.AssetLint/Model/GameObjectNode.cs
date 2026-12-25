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
        public bool IsActive => Get("m_IsActive") != "0";

        /// <summary>親から根までを、近い順に返す</summary>
        public IEnumerable<GameObjectNode> Ancestors => Parent == null ? Enumerable.Empty<GameObjectNode>() : Parent.Ancestors.Prepend(Parent);

        /// <summary>自分と子孫。UI が描かれる順に並ぶ</summary>
        public IEnumerable<GameObjectNode> SelfAndDescendants => _children.SelectMany(child => child.SelfAndDescendants).Prepend(this);

        /// <summary>ファイルの根のオブジェクトか</summary>
        public bool IsRoot => Transform?.Source.GetReference("m_Father") == null;

        /// <summary>このファイルに置いた Prefab の、根のオブジェクトか</summary>
        public bool IsInstanceRoot => Instance != null && Parent?.Instance != Instance;

        internal long FileId { get; }
        internal ComponentNode? Transform => Find(ComponentTypes.RECT_TRANSFORM) ?? Find(ComponentTypes.TRANSFORM);

        private readonly List<GameObjectNode> _children = new();
        private readonly List<ComponentNode> _components = new();

        internal GameObjectNode(long fileId, AssetObject source) : base(source) => FileId = fileId;

        /// <summary>その型の部品。継承した型も含む</summary>
        public ComponentNode? Find(string typeName) => _components.Find(component => component.Is(typeName));

        /// <summary>そのどれかの型の部品が付いているか。継承した型も含む</summary>
        public bool Has(params string[] typeNames) => _components.Exists(component => component.Is(typeNames));

        internal void Add(ComponentNode component) => _components.Add(component);

        internal void SetParent(GameObjectNode parent)
        {
            Parent = parent;
            parent._children.Add(this);
        }

        /// <summary>子を、渡した Transform の ID の順に並べる。入れ子の Prefab に足した子は ID の並びに無いので、Unity と同じく後ろに置く</summary>
        internal void SortChildren(List<long> transformIds)
        {
            var sorted = _children.OrderBy(child => transformIds.IndexOf(child.Transform!.FileId) is var index and >= 0 ? index : int.MaxValue).ToList();
            _children.Clear();
            _children.AddRange(sorted);
        }

        /// <summary>自分と子孫の、GameObject と部品の ID</summary>
        internal IEnumerable<long> GetIds() => SelfAndDescendants.SelectMany(node => node._components.Select(component => component.FileId).Append(node.FileId));
    }
}
