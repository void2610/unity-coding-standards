using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// ファイルの中に置かれた、入れ子の Prefab。元の Prefab と、上書きした値だけが書かれている
    /// </summary>
    public sealed class PrefabInstanceNode
    {
        private const string MODIFICATIONS = "m_Modification.m_Modifications";

        /// <summary>置いた先の Transform。根に置いていれば null</summary>
        internal UnityReference? Parent { get; }

        /// <summary>上書きしている、元の Prefab のオブジェクト</summary>
        internal IEnumerable<UnityReference> Targets => _overrides.Keys;

        private readonly Dictionary<UnityReference, Dictionary<string, UnityValue>> _overrides = new();
        private readonly UnityProject _project;

        internal PrefabInstanceNode(UnityObject source, UnityProject project)
        {
            _project = project;
            Parent = source.GetReference("m_Modification.m_TransformParent");
            foreach (var path in source.GetElements(MODIFICATIONS))
            {
                if (source.GetReference(path + ".target") is not { } target || source.Get(path + ".propertyPath") is not { } property) continue;

                if (!_overrides.TryGetValue(target, out var values)) _overrides[target] = values = new Dictionary<string, UnityValue>();
                values[property] = new UnityValue(source.Get(path + ".value") ?? "", source.LineOf(path + ".propertyPath"));
            }
        }

        /// <summary>元の Prefab のオブジェクトに、ここでの上書きを重ねる</summary>
        internal PrefabOverrides Apply(UnityReference target)
        {
            return new PrefabOverrides(_project.FindOriginal(target), _overrides.GetValueOrDefault(target) ?? new Dictionary<string, UnityValue>());
        }
    }

    /// <summary>元の Prefab の値に、上書きを重ねたもの</summary>
    internal sealed class PrefabOverrides : IPropertySource
    {
        private readonly IPropertySource? _original;
        private readonly Dictionary<string, UnityValue> _overrides;

        public PrefabOverrides(IPropertySource? original, Dictionary<string, UnityValue> overrides)
        {
            _original = original;
            _overrides = overrides;
        }

        public string? Get(string propertyPath) => _overrides.TryGetValue(propertyPath, out var value) ? value.Text : _original?.Get(propertyPath);

        public bool Contains(string propertyPath) => FindKey(propertyPath) != null;

        public int? LineOf(string propertyPath) => FindKey(propertyPath) is { } key ? _overrides[key].Line : null;

        private string? FindKey(string propertyPath) => _overrides.Keys.FirstOrDefault(key => key == propertyPath || key.StartsWith(propertyPath + ".", StringComparison.Ordinal));
    }
}
