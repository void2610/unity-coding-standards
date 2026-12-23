using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// このファイルで値を決めている RectTransform。入れ子の Prefab の値を上書きしていれば、上書きまで重ねた後の値を返す
    /// </summary>
    public sealed class RectTransformNode
    {
        public string Name { get; }
        public int Line { get; }

        /// <summary>このファイルの根のオブジェクトか。ほかのオブジェクトの下に置いた Prefab の根は含まない</summary>
        public bool IsAssetRoot { get; }

        /// <summary>位置や大きさを決めている、ほかの部品。自分で決めていれば null</summary>
        public string? DrivenBy { get; }

        internal long FileId { get; }

        private readonly IPropertySource _source;

        internal RectTransformNode(long fileId, string name, int line, bool isAssetRoot, string? drivenBy, IPropertySource source)
        {
            FileId = fileId;
            Name = name;
            Line = line;
            IsAssetRoot = isAssetRoot;
            DrivenBy = drivenBy;
            _source = source;
        }

        /// <summary>値をこのファイルで決めているか。入れ子の Prefab のままなら、直す相手は元の Prefab なので false</summary>
        public bool Declares(string propertyPath) => _source is not PrefabOverrides overrides || overrides.Contains(propertyPath);

        /// <summary>組になった値 (m_AnchorMin など)。分からない成分があれば null</summary>
        public Vector2? GetVector2(string propertyPath) => Read(propertyPath + ".x") is { } x && Read(propertyPath + ".y") is { } y ? new Vector2(x, y) : null;

        private float? Read(string propertyPath) => float.TryParse(_source.Get(propertyPath), out var value) ? value : null;
    }

    public readonly record struct Vector2(float X, float Y)
    {
        public static readonly Vector2 Center = new(0.5f, 0.5f);
        public static readonly Vector2 One = new(1f, 1f);

        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
