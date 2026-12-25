using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 訳の表。Unity Localization の Shared Table Data から、表ごとのキーを読む
    /// </summary>
    internal sealed partial class StringTables
    {
        private const string FILE_SUFFIX = " Shared Data.asset";

        /// <summary>表が 1 つも無いか。訳を持たないゲームなら true</summary>
        public bool IsEmpty => _keys.Count == 0;

        // 参照は「GUID:」に続けた GUID か、表の名前で書かれる
        private readonly Dictionary<string, HashSet<string>> _keys = new();
        private readonly HashSet<string> _names = new();

        public StringTables(string root, IEnumerable<string> paths)
        {
            foreach (var text in paths.Where(path => path.EndsWith(FILE_SUFFIX, StringComparison.Ordinal)).Select(path => File.ReadAllText(Path.Combine(root, path))))
            {
                var keys = KeyPattern().Matches(text).SelectMany(match => new[] { match.Groups["id"].Value, match.Groups["key"].Value }).ToHashSet();
                _names.UnionWith(KeyPattern().Matches(text).Select(match => match.Groups["key"].Value.Trim()));
                _keys["GUID:" + GuidPattern().Match(text).Groups[1].Value] = _keys[NamePattern().Match(text).Groups[1].Value.Trim()] = keys;
            }
        }

        [GeneratedRegex(@"m_TableCollectionNameGuidString: (\w+)")]
        private static partial Regex GuidPattern();

        [GeneratedRegex(@"m_TableCollectionName: (.+)")]
        private static partial Regex NamePattern();

        [GeneratedRegex(@"  - m_Id: (?<id>-?\d+)\s+m_Key: (?<key>.+)")]
        private static partial Regex KeyPattern();

        /// <summary>どれかの表に、その名前のキーがあるか</summary>
        public bool ContainsName(string? key) => key != null && _names.Contains(key);

        /// <summary>その表に、その ID か名前のキーがあるか</summary>
        public bool Contains(string? table, string? id, string? key) => table != null && _keys.TryGetValue(table, out var keys) && keys.Contains(id is null or "0" ? key ?? "" : id);
    }
}
