namespace Void2610.Unity.AssetLint.Yaml
{
    /// <summary>
    /// Unity の YAML に書かれたオブジェクト 1 つ。値は Unity の propertyPath と同じ名前 (m_AnchorMin.x、m_Children.Array.data[0].fileID) で引く
    /// </summary>
    public sealed class UnityObject : IPropertySource
    {
        public int ClassId { get; }
        public long FileId { get; }

        /// <summary>入れ子の Prefab の中身を指すだけの、値を持たないオブジェクトか</summary>
        public bool IsStripped { get; }

        /// <summary>ファイルの中で始まる行 (1 始まり)</summary>
        public int Line { get; }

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

        public int LineOf(string propertyPath) => _values.TryGetValue(propertyPath, out var value) ? value.Line : Line;

        /// <summary>参照しているオブジェクト。何も指していなければ null</summary>
        public UnityReference? GetReference(string propertyPath) => UnityReference.Parse(Get(propertyPath + ".fileID"), Get(propertyPath + ".guid"));

        /// <summary>配列の要素の propertyPath を順に返す</summary>
        public IEnumerable<string> GetElements(string arrayPath)
        {
            var size = int.TryParse(Get(arrayPath + ".Array.size"), out var value) ? value : 0;
            for (var i = 0; i < size; i++) yield return $"{arrayPath}.Array.data[{i}]";
        }
    }

    /// <summary>propertyPath で値を引ける相手</summary>
    public interface IPropertySource
    {
        /// <summary>値。書かれていないか、元の Prefab をたどれず分からなければ null</summary>
        string? Get(string propertyPath);
    }

    /// <summary>値と、書かれていた行</summary>
    public readonly record struct UnityValue(string Text, int Line);

    /// <summary>オブジェクトへの参照。同じファイルの中なら Guid は null</summary>
    public readonly record struct UnityReference(long FileId, string? Guid)
    {
        public static UnityReference? Parse(string? fileId, string? guid) => long.TryParse(fileId, out var id) && id != 0 ? new UnityReference(id, guid) : null;
    }
}
