using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// ファイルの中に置かれた、入れ子の Prefab。元の Prefab への参照と、上書きした値だけが書かれている
    /// </summary>
    internal sealed class PrefabInstance
    {
        public const int CLASS_ID = 1001;

        private const string MODIFICATION = "m_Modification.";

        private static readonly Dictionary<string, UnityValue> NoOverrides = new();

        /// <summary>元の Prefab の GUID</summary>
        public string? SourceGuid { get; }

        /// <summary>置いた先の Transform。根に置いていれば null</summary>
        public UnityReference? Parent { get; }

        /// <summary>このファイルで外した、元の Prefab の GameObject と部品</summary>
        public IReadOnlyList<long> RemovedIds { get; }

        /// <summary>値を上書きしている、元の Prefab での ID</summary>
        public IEnumerable<long> OverriddenIds => _overrides.Keys;

        private readonly long _fileId;
        private readonly Dictionary<long, Dictionary<string, UnityValue>> _overrides = new();

        public PrefabInstance(UnityObject source)
        {
            _fileId = source.FileId;
            SourceGuid = source.GetReference("m_SourcePrefab")?.Guid;
            Parent = source.GetReference(MODIFICATION + "m_TransformParent");
            RemovedIds = new[] { "m_RemovedComponents", "m_RemovedGameObjects" }.SelectMany(name => source.GetElements(MODIFICATION + name)).Select(path => source.GetReference(path)?.FileId ?? 0).ToList();
            foreach (var path in source.GetElements(MODIFICATION + "m_Modifications")) ReadOverride(source, path);
        }

        /// <summary>元の Prefab での ID を、このファイルでの ID に直す。Unity が決めている式</summary>
        public long ToLocalId(long sourceId) => (_fileId ^ sourceId) & long.MaxValue;

        public IReadOnlyDictionary<string, UnityValue> OverridesOf(long sourceId) => _overrides.GetValueOrDefault(sourceId) ?? NoOverrides;

        private void ReadOverride(UnityObject source, string path)
        {
            if (source.GetReference(path + ".target") is not { } target || source.Get(path + ".propertyPath") is not { } property) return;

            if (!_overrides.TryGetValue(target.FileId, out var values)) _overrides[target.FileId] = values = new Dictionary<string, UnityValue>();
            var line = source.LineOf(path + ".propertyPath");
            var value = source.Get(path + ".value") ?? "";
            values[property] = new UnityValue(value, line);
            if (value.Length > 0) return;

            // 値が空なら、参照の上書きかもしれない
            foreach (var name in new[] { ".fileID", ".guid" })
            {
                if (source.Get($"{path}.objectReference{name}") is { } part) values[property + name] = new UnityValue(part, line);
            }
        }
    }
}
