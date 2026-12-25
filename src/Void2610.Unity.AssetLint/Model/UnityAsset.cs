using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// .prefab か .unity の 1 ファイル。入れ子の Prefab を展開し、Unity で開いたときと同じ階層を組み立てる
    /// </summary>
    public sealed class UnityAsset
    {
        private const int GAME_OBJECT = 1;

        /// <summary>プロジェクトの根からのパス。区切りは /</summary>
        public string Path { get; }
        public bool IsPrefab => Path.EndsWith(".prefab", StringComparison.Ordinal);

        public UnityProject Project { get; }

        /// <summary>根の GameObject。シーンには複数ある</summary>
        public IEnumerable<GameObjectNode> Roots => GameObjects.Where(node => node.IsRoot);

        /// <summary>すべての GameObject。入れ子の Prefab の中身も含む</summary>
        public IReadOnlyList<GameObjectNode> GameObjects { get; }

        /// <summary>このファイルに置いた Prefab</summary>
        internal IEnumerable<PrefabInstance> Instances => _instances.Values;

        private HashSet<long> WiredIds => _wiredIds ??= FindComponents().SelectMany(component => component.ReadWires()).Select(Resolve).ToHashSet();

        private readonly Dictionary<long, AssetObject> _objects = new();
        private readonly Dictionary<long, ComponentNode> _components = new();
        private readonly Dictionary<long, PrefabInstance> _instances;
        // シーンでは、入れ子の Prefab の中を指す ID が、式で決まる ID と違う
        private readonly Dictionary<long, long> _aliases = new();
        private HashSet<long>? _wiredIds;

        internal UnityAsset(string path, string text, UnityProject project)
        {
            Path = path;
            Project = project;
            var sources = UnityYamlReader.Read(text);
            foreach (var source in sources.Where(source => !source.IsStripped && source.ClassId != PrefabInstance.CLASS_ID)) _objects[source.FileId] = new DirectObject(source);

            _instances = sources.Where(source => source.ClassId == PrefabInstance.CLASS_ID).ToDictionary(source => source.FileId, source => new PrefabInstance(source));
            foreach (var instance in _instances.Values) Expand(instance, project);
            foreach (var source in sources.Where(source => source.IsStripped))
            {
                if (source.GetReference("m_PrefabInstance") is not { } reference || source.GetReference("m_CorrespondingSourceObject") is not { } original) continue;
                if (_instances.TryGetValue(reference.FileId, out var instance)) _aliases[source.FileId] = instance.ToLocalId(original.FileId);
            }
            GameObjects = CreateHierarchy(project);
        }

        /// <summary>その型の部品をすべて返す。型を渡さなければ、すべての部品を返す。入れ子の Prefab の中の部品も含む</summary>
        public IEnumerable<ComponentNode> FindComponents(params string[] typeNames) => GameObjects.SelectMany(node => node.Components).Where(component => typeNames.Length == 0 || typeNames.Contains(component.TypeName));

        /// <summary>C# が使っているフィールドから指されているか</summary>
        internal bool IsWired(GameObjectNode node) => WiredIds.Contains(node.FileId) || node.Components.Any(component => WiredIds.Contains(component.FileId));

        internal bool Contains(long fileId) => _objects.ContainsKey(fileId);

        /// <summary>このファイルに置いた Prefab の中の、その部品にあたるもの</summary>
        internal IEnumerable<ComponentNode> FindPlaced(string prefabGuid, long sourceId) => _instances.Values.Where(instance => instance.SourceGuid == prefabGuid).Select(instance => _components.GetValueOrDefault(instance.ToLocalId(sourceId))).OfType<ComponentNode>();

        internal ComponentNode? FindComponent(UnityReference reference) => _components.GetValueOrDefault(Resolve(reference));

        internal GameObjectNode? FindGameObject(UnityReference reference) => GameObjects.FirstOrDefault(node => node.FileId == Resolve(reference));

        private void Expand(PrefabInstance instance, UnityProject project)
        {
            if (project.FindPrefab(instance.SourceGuid) is not { } original) return;

            var removed = instance.RemovedIds.ToHashSet();
            foreach (var node in original.GameObjects.Where(node => removed.Contains(node.FileId)).ToList()) removed.UnionWith(node.GetIds());
            foreach (var (id, source) in original._objects.Where(pair => !removed.Contains(pair.Key))) _objects[instance.ToLocalId(id)] = new NestedObject(source, instance, instance.OverridesOf(id));
        }

        private List<GameObjectNode> CreateHierarchy(UnityProject project)
        {
            var nodes = _objects.Where(pair => pair.Value.ClassId == GAME_OBJECT).ToDictionary(pair => pair.Key, pair => new GameObjectNode(pair.Key, pair.Value));
            foreach (var (id, source) in _objects)
            {
                if (source.GetReference("m_GameObject") is not { } owner || !nodes.TryGetValue(Resolve(owner), out var node)) continue;

                var component = new ComponentNode(this, node, project.GetTypeName(source), id, source);
                _components[id] = component;
                node.Add(component);
            }
            foreach (var node in nodes.Values)
            {
                if (node.Transform?.Source.GetReference("m_Father") is { } father && FindComponent(father) is { } parent) node.SetParent(parent.Owner);
            }
            foreach (var node in nodes.Values.Where(node => node.Children.Count > 1)) node.SortChildren(ReadChildIds(node.Transform!.Source).ToList());
            return nodes.Values.ToList();
        }

        private IEnumerable<long> ReadChildIds(AssetObject transform)
        {
            for (var i = 0; transform.GetReference($"m_Children.Array.data[{i}]") is { } child; i++) yield return Resolve(child);
        }

        private long Resolve(UnityReference reference) => _aliases.GetValueOrDefault(reference.FileId, reference.FileId);
    }
}
