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

        internal AssetObject Source { get; }

        private protected AssetNode(AssetObject source) => Source = source;

        /// <summary>値。書かれていなければ null</summary>
        public string? Get(string propertyPath) => Source.Get(propertyPath);

        /// <summary>組になった値 (m_AnchorMin など)。書かれていなければ null</summary>
        public Vector2? GetVector2(string propertyPath) => GetFloat(propertyPath + ".x") is { } x && GetFloat(propertyPath + ".y") is { } y ? new Vector2(x, y) : null;

        /// <summary>このファイルで決めている値があるか。無ければ、直す相手は元の Prefab なので違反にしない</summary>
        public bool Declares(params string[] propertyPaths) => propertyPaths.Any(path => Source.LineOf(path) != null);

        /// <summary>このファイルで値を決めている行。複数あればいちばん上</summary>
        public int LineOf(params string[] propertyPaths) => propertyPaths.Min(path => Source.LineOf(path)) ?? 1;

        private float? GetFloat(string propertyPath) => float.TryParse(Get(propertyPath), CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    public readonly record struct Vector2(float X, float Y)
    {
        public static readonly Vector2 Center = new(0.5f, 0.5f);
        public static readonly Vector2 One = new(1f, 1f);

        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
