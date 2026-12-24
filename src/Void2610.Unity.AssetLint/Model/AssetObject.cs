using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// ファイルを Unity で開いたときに現れるオブジェクト 1 つの値
    /// </summary>
    internal abstract class AssetObject
    {
        public abstract int ClassId { get; }

        /// <summary>このファイルで始まる行。入れ子の Prefab のものなら、いちばん上の上書きの行</summary>
        public abstract int? Line { get; }

        /// <summary>このファイルに書かれている値の propertyPath。入れ子の Prefab のものなら、上書きしている分だけ</summary>
        public abstract IEnumerable<string> DeclaredPaths { get; }

        public abstract string? Get(string propertyPath);

        /// <summary>参照しているオブジェクト。同じファイルの中なら、このファイルでの ID で返す</summary>
        public abstract UnityReference? GetReference(string propertyPath);

        /// <summary>このファイルで値を決めている行。入れ子の Prefab のままなら null</summary>
        public abstract int? LineOf(string propertyPath);
    }

    /// <summary>ファイルに直接書かれているオブジェクト</summary>
    internal sealed class DirectObject : AssetObject
    {
        public override int ClassId => _source.ClassId;

        public override int? Line => _source.Line;

        public override IEnumerable<string> DeclaredPaths => _source.Paths;

        private readonly UnityObject _source;

        public DirectObject(UnityObject source) => _source = source;

        public override string? Get(string propertyPath) => _source.Get(propertyPath);

        public override UnityReference? GetReference(string propertyPath) => _source.GetReference(propertyPath);

        public override int? LineOf(string propertyPath) => _source.LineOf(propertyPath);
    }

    /// <summary>入れ子の Prefab から来たオブジェクト。元の値に、このファイルでの上書きを重ねる</summary>
    internal sealed class NestedObject : AssetObject
    {
        public override int ClassId => _original.ClassId;

        public override int? Line => _overrides.Count > 0 ? _overrides.Values.Min(value => value.Line) : null;

        public override IEnumerable<string> DeclaredPaths => _overrides.Keys;

        private readonly AssetObject _original;
        private readonly PrefabInstance _instance;
        private readonly IReadOnlyDictionary<string, UnityValue> _overrides;

        public NestedObject(AssetObject original, PrefabInstance instance, IReadOnlyDictionary<string, UnityValue> overrides)
        {
            _original = original;
            _instance = instance;
            _overrides = overrides;
        }

        public override string? Get(string propertyPath) => _overrides.TryGetValue(propertyPath, out var value) ? value.Text : _original.Get(propertyPath);

        public override UnityReference? GetReference(string propertyPath)
        {
            if (_overrides.TryGetValue(propertyPath + ".fileID", out var fileId)) return UnityReference.Parse(fileId.Text, _overrides.TryGetValue(propertyPath + ".guid", out var guid) ? guid.Text : null);

            return _original.GetReference(propertyPath) switch
            {
                { Guid: null } reference => new UnityReference(_instance.ToLocalId(reference.FileId), null),
                // 元の Prefab の根は、置いた先のオブジェクトの子になる
                null when propertyPath == "m_Father" => _instance.Parent,
                var reference => reference,
            };
        }

        public override int? LineOf(string propertyPath) => UnityObject.FindLine(_overrides, propertyPath);
    }
}
