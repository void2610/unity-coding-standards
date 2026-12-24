namespace Void2610.Unity.AssetLint.Yaml
{
    /// <summary>
    /// Unity の YAML に書かれたオブジェクト 1 つ。値は Unity の propertyPath と同じ名前 (m_AnchorMin.x、m_Children.Array.data[0].fileID) で引く
    /// </summary>
    public sealed class UnityObject
    {
        public int ClassId { get; }
        public long FileId { get; }

        /// <summary>入れ子の Prefab の中身を指すだけの、値を持たないオブジェクトか</summary>
        public bool IsStripped { get; }

        /// <summary>ファイルの中で始まる行 (1 始まり)</summary>
        public int Line { get; }

        /// <summary>書かれているすべての値の propertyPath</summary>
        public IEnumerable<string> Paths => _values.Keys;

        private readonly Dictionary<string, UnityValue> _values;

        public UnityObject(int classId, long fileId, bool isStripped, int line, Dictionary<string, UnityValue> values)
        {
            ClassId = classId;
            FileId = fileId;
            IsStripped = isStripped;
            Line = line;
            _values = values;
        }

        public string? Get(string propertyPath) => _values.TryGetValue(propertyPath, out var value) ? value.Text : null;

        /// <summary>値の書かれた行。m_AnchorMin のような組なら最初の行、書かれていなければオブジェクトの始まる行</summary>
        public int LineOf(string propertyPath) => FindLine(_values, propertyPath) ?? Line;

        /// <summary>参照しているオブジェクト。何も指していなければ null</summary>
        public UnityReference? GetReference(string propertyPath) => UnityReference.Parse(Get(propertyPath + ".fileID"), Get(propertyPath + ".guid"));

        /// <summary>配列の要素の propertyPath を順に返す</summary>
        public IEnumerable<string> GetElements(string arrayPath)
        {
            var size = int.TryParse(Get(arrayPath + ".Array.size"), out var value) ? value : 0;
            for (var i = 0; i < size; i++) yield return $"{arrayPath}.Array.data[{i}]";
        }

        internal static int? FindLine(IReadOnlyDictionary<string, UnityValue> values, string propertyPath)
        {
            if (values.TryGetValue(propertyPath, out var value)) return value.Line;

            var children = values.Where(pair => pair.Key.StartsWith(propertyPath + ".", StringComparison.Ordinal)).Select(pair => pair.Value.Line).ToList();
            return children.Count > 0 ? children.Min() : null;
        }
    }

    /// <summary>値と、書かれていた行</summary>
    public readonly record struct UnityValue(string Text, int Line);

    /// <summary>オブジェクトへの参照。同じファイルの中なら Guid は null</summary>
    public readonly record struct UnityReference(long FileId, string? Guid)
    {
        public static UnityReference? Parse(string? fileId, string? guid) => long.TryParse(fileId, out var id) && id != 0 ? new UnityReference(id, guid) : null;
    }
}
