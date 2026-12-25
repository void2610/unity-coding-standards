using System.Globalization;
using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// GameObject か部品。値は Unity の SerializedProperty と同じ名前で引き、入れ子の Prefab なら上書きまで重ねた値を返す
    /// </summary>
    public abstract class AssetNode
    {
        /// <summary>入れ子の Prefab から来たものか。このファイルで足したものなら false</summary>
        public bool IsNested => Source is NestedObject;

        /// <summary>このファイルに書かれている値の propertyPath。入れ子の Prefab のものなら、上書きしている分だけ</summary>
        public IEnumerable<string> DeclaredPaths => Source.DeclaredPaths;

        internal AssetObject Source { get; }

        /// <summary>このファイルに置いた、どの Prefab から来たか。このファイルで足したものなら null</summary>
        internal PrefabInstance? Instance => (Source as NestedObject)?.Instance;

        private protected AssetNode(AssetObject source) => Source = source;

        /// <summary>値。書かれていなければ null</summary>
        public string? Get(string propertyPath) => Source.Get(propertyPath);

        public float? GetFloat(string propertyPath) => float.TryParse(Get(propertyPath), CultureInfo.InvariantCulture, out var value) ? value : null;

        /// <summary>組になった値 (m_AnchorMin など)。書かれていなければ null</summary>
        public Vector2? GetVector2(string propertyPath) => GetFloat(propertyPath + ".x") is { } x && GetFloat(propertyPath + ".y") is { } y ? new Vector2(x, y) : null;

        /// <summary>参照しているオブジェクト。同じファイルの中なら Guid は null。何も指していなければ null</summary>
        public UnityReference? GetReference(string propertyPath) => Source.GetReference(propertyPath);

        /// <summary>このファイルで決めている値があるか。無ければ、直す相手は元の Prefab なので違反にしない</summary>
        public bool Declares(params string[] propertyPaths) => propertyPaths.Any(path => Source.LineOf(path) != null);

        /// <summary>このファイルで初めて出てくる値があるか。置いた Prefab の根には、Unity が元と同じ値を必ず書き写す。値そのものの違反は、書き写しただけなら元の Prefab の側だけで知らせる</summary>
        public bool Introduces(params string[] propertyPaths) => propertyPaths.Any(Source.Introduces);

        /// <summary>このファイルで値を決めている行。複数あればいちばん上。値を渡さなければ、オブジェクトの始まる行</summary>
        public int LineOf(params string[] propertyPaths) => (propertyPaths.Length == 0 ? Source.Line : propertyPaths.Min(path => Source.LineOf(path))) ?? 1;
    }
}
