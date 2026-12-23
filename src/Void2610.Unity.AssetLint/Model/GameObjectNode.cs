using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// ファイルに直接書かれている GameObject。入れ子の Prefab の中身は含まない
    /// </summary>
    public sealed class GameObjectNode
    {
        public UnityObject Source { get; }
        public string Name => Source.Get("m_Name") ?? "";
        public GameObjectNode? Parent { get; internal set; }
        public IReadOnlyList<GameObjectNode> Children => ChildList;
        public IReadOnlyList<ComponentNode> Components => ComponentList;

        internal List<GameObjectNode> ChildList { get; } = new();
        internal List<ComponentNode> ComponentList { get; } = new();

        public GameObjectNode(UnityObject source) => Source = source;

        public ComponentNode? Find(string typeName) => ComponentList.Find(component => component.TypeName == typeName);

        public bool Has(params string[] typeNames) => ComponentList.Exists(component => typeNames.Contains(component.TypeName));
    }

    /// <summary>GameObject に付いている部品</summary>
    public sealed record ComponentNode(GameObjectNode Owner, string TypeName, UnityObject Source);
}
