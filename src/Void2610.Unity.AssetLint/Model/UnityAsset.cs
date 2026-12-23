using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// .prefab か .unity の 1 ファイル。ルールはここから、階層・部品・RectTransform をたどる
    /// </summary>
    public sealed class UnityAsset
    {
        private const int GAME_OBJECT = 1;
        private const int PREFAB_INSTANCE = 1001;

        // RectTransform だけが持つ値。上書きの相手が RectTransform かを、元の Prefab をたどれないときにも見分ける
        private static readonly string[] RectProperties = { "m_AnchorMin", "m_AnchorMax", "m_Pivot", "m_AnchoredPosition", "m_SizeDelta" };

        /// <summary>プロジェクトの根からのパス。区切りは /</summary>
        public string Path { get; }
        public bool IsPrefab => Path.EndsWith(".prefab", StringComparison.Ordinal);

        /// <summary>このファイルに直接書かれている GameObject</summary>
        public IReadOnlyList<GameObjectNode> GameObjects { get; }

        /// <summary>このファイルで値を決めている RectTransform</summary>
        public IReadOnlyList<RectTransformNode> RectTransforms => _rectTransforms ??= CreateRectTransforms().ToList();

        private readonly UnityProject _project;
        private readonly Dictionary<long, UnityObject> _objects;
        private readonly Dictionary<long, GameObjectNode> _owners = new();
        private readonly Dictionary<long, PrefabInstanceNode> _instances;
        private IReadOnlyList<RectTransformNode>? _rectTransforms;

        internal UnityAsset(string path, string text, UnityProject project)
        {
            Path = path;
            _project = project;
            _objects = UnityYamlReader.Read(text).ToDictionary(source => source.FileId);
            _instances = _objects.Values.Where(source => source.ClassId == PREFAB_INSTANCE).ToDictionary(source => source.FileId, source => new PrefabInstanceNode(source, project));
            GameObjects = CreateHierarchy();
        }

        /// <summary>オブジェクトの値。入れ子の Prefab の中身なら、このファイルでの上書きまで重ねる</summary>
        internal IPropertySource? Find(long fileId)
        {
            if (!_objects.TryGetValue(fileId, out var source)) return null;
            if (!source.IsStripped) return source;
            if (source.GetReference("m_CorrespondingSourceObject") is not { } original) return null;

            return source.GetReference("m_PrefabInstance") is { } instance && _instances.TryGetValue(instance.FileId, out var node) ? node.Apply(original) : _project.FindOriginal(original);
        }

        private List<GameObjectNode> CreateHierarchy()
        {
            var nodes = _objects.Values.Where(source => source.ClassId == GAME_OBJECT && !source.IsStripped).ToDictionary(source => source.FileId, source => new GameObjectNode(source));
            foreach (var source in _objects.Values)
            {
                if (source.GetReference("m_GameObject") is not { } owner || !nodes.TryGetValue(owner.FileId, out var node)) continue;

                node.ComponentList.Add(new ComponentNode(node, TypeNameOf(source), source));
                _owners[source.FileId] = node;
            }
            foreach (var node in nodes.Values)
            {
                if (TransformOf(node)?.GetReference("m_Father") is not { } father || !_owners.TryGetValue(father.FileId, out var parent)) continue;

                node.Parent = parent;
                parent.ChildList.Add(node);
            }
            return nodes.Values.ToList();
        }

        private string TypeNameOf(UnityObject source)
        {
            var name = ComponentTypes.NameOf(source.ClassId);
            if (name != ComponentTypes.SCRIPT || source.GetReference("m_Script") is not { Guid: { } guid }) return name;

            return ComponentTypes.NameOfPackageScript(guid) ?? _project.FindScriptName(guid) ?? name;
        }

        private static UnityObject? TransformOf(GameObjectNode node) => node.Components.FirstOrDefault(component => component.TypeName is ComponentTypes.RECT_TRANSFORM or "Transform")?.Source;

        private IEnumerable<RectTransformNode> CreateRectTransforms()
        {
            foreach (var node in GameObjects)
            {
                if (node.Find(ComponentTypes.RECT_TRANSFORM) is not { Source: var source }) continue;

                var isRoot = source.GetReference("m_Father") == null;
                yield return new RectTransformNode(source.FileId, node.Name, source.Line, isRoot, LayoutDriver.Of(node), source);
            }
            foreach (var instance in _instances.Values)
            {
                foreach (var target in instance.Targets)
                {
                    var overrides = instance.Apply(target);
                    var original = _project.FindRectTransform(target);
                    // 大きさは Transform にもあるので、RectTransform と分かっているときだけ見る
                    var line = RectProperties.Select(overrides.LineOf).Min() ?? (original != null ? overrides.LineOf("m_LocalScale") : null);
                    if (line == null) continue;

                    // 根は置いた先に従う。中のオブジェクトは元の Prefab での従い方のまま
                    var isRoot = original is not { IsAssetRoot: false };
                    var drivenBy = isRoot ? DriverOfChild(instance.Parent) : original!.DrivenBy;
                    // 置いた先が無ければ Prefab Variant で、元の Prefab の根がこのファイルの根になる
                    yield return new RectTransformNode(target.FileId, original?.Name ?? "(入れ子の Prefab)", line.Value, isRoot && instance.Parent == null, drivenBy, overrides);
                }
            }
        }

        // 置いた先が並べる部品を持っていれば、その名前を返す
        private string? DriverOfChild(UnityReference? transform)
        {
            if (transform is not { } parent) return null;
            if (_owners.TryGetValue(parent.FileId, out var node)) return LayoutDriver.OfChild(node);

            var source = _objects.GetValueOrDefault(parent.FileId)?.GetReference("m_CorrespondingSourceObject");
            return source is { } original ? _project.FindOwner(original) is { } owner ? LayoutDriver.OfChild(owner) : null : null;
        }

        internal GameObjectNode? FindOwner(long componentId) => _owners.GetValueOrDefault(componentId);
    }
}
