using System.Globalization;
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

        /// <summary>すべての値の propertyPath。入れ子の Prefab のものなら、元の値も含む</summary>
        public abstract IEnumerable<string> Paths { get; }

        public abstract string? Get(string propertyPath);

        /// <summary>参照しているオブジェクト。同じファイルの中なら、このファイルでの ID で返す</summary>
        public abstract UnityReference? GetReference(string propertyPath);

        /// <summary>このファイルで値を決めている行。入れ子の Prefab のままなら null</summary>
        public abstract int? LineOf(string propertyPath);

        /// <summary>このファイルで初めて出てくる値か。入れ子の Prefab のものなら、元と違う値に上書きしているか</summary>
        public abstract bool Introduces(string propertyPath);
    }

    /// <summary>ファイルに直接書かれているオブジェクト</summary>
    internal sealed class DirectObject : AssetObject
    {
        public override int ClassId => _source.ClassId;

        public override int? Line => _source.Line;

        public override IEnumerable<string> DeclaredPaths => _source.Paths;

        public override IEnumerable<string> Paths => _source.Paths;

        private readonly UnityObject _source;

        public DirectObject(UnityObject source) => _source = source;

        public override string? Get(string propertyPath) => _source.Get(propertyPath);

        public override UnityReference? GetReference(string propertyPath) => _source.GetReference(propertyPath);

        public override int? LineOf(string propertyPath) => _source.LineOf(propertyPath);

        public override bool Introduces(string propertyPath) => true;
    }

    /// <summary>入れ子の Prefab から来たオブジェクト。元の値に、このファイルでの上書きを重ねる</summary>
    internal sealed class NestedObject : AssetObject
    {
        public override int ClassId => _original.ClassId;

        public override int? Line => _overrides.Count > 0 ? _overrides.Values.Min(value => value.Line) : null;

        public override IEnumerable<string> DeclaredPaths => _overrides.Keys;

        public override IEnumerable<string> Paths => _original.Paths.Union(_overrides.Keys);

        /// <summary>このファイルに置いた、どの Prefab から来たか</summary>
        public PrefabInstance Instance { get; }

        // 端数の丸めで出る差は見逃す
        private const float TOLERANCE = 0.001f;

        private readonly AssetObject _original;
        private readonly IReadOnlyDictionary<string, UnityValue> _overrides;

        public NestedObject(AssetObject original, PrefabInstance instance, IReadOnlyDictionary<string, UnityValue> overrides)
        {
            _original = original;
            Instance = instance;
            _overrides = overrides;
        }

        public override string? Get(string propertyPath) => _overrides.TryGetValue(propertyPath, out var value) ? value.Text : _original.Get(propertyPath);

        public override UnityReference? GetReference(string propertyPath)
        {
            if (_overrides.TryGetValue(propertyPath + ".fileID", out var fileId)) return UnityReference.Parse(fileId.Text, _overrides.TryGetValue(propertyPath + ".guid", out var guid) ? guid.Text : null);

            return _original.GetReference(propertyPath) switch
            {
                { Guid: null } reference => new UnityReference(Instance.ToLocalId(reference.FileId), null),
                // 元の Prefab の根は、置いた先のオブジェクトの子になる
                null when propertyPath == "m_Father" => Instance.Parent,
                var reference => reference,
            };
        }

        public override int? LineOf(string propertyPath) => UnityObject.FindLine(_overrides, propertyPath);

        public override bool Introduces(string propertyPath) => _overrides.Any(pair => (pair.Key == propertyPath || pair.Key.StartsWith(propertyPath + ".", StringComparison.Ordinal)) && !IsSame(pair.Value.Text, _original.Get(pair.Key)));

        // 参照の上書きは、値を空にして別の行に書かれる
        private static bool IsSame(string value, string? original)
        {
            return value == (original ?? "") || float.TryParse(value, CultureInfo.InvariantCulture, out var a) && float.TryParse(original, CultureInfo.InvariantCulture, out var b) && Math.Abs(a - b) < TOLERANCE;
        }
    }
}
