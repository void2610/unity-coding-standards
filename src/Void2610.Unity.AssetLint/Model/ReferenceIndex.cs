using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// アセットから指されている GUID の一覧。Addressables のグループに入れたものも、グループの側から指されている
    /// </summary>
    internal sealed partial class ReferenceIndex
    {
        // 書体の画像を抱えたアセットは数十 MB あるが、Prefab もスクリプトも指さない
        private const long MAX_LENGTH = 10_000_000;

        private static readonly string[] Extensions = { ".prefab", ".unity", ".asset", ".controller", ".overrideController", ".playable" };

        private readonly HashSet<string> _guids = new();

        public ReferenceIndex(string root, IEnumerable<string> paths)
        {
            foreach (var path in paths.Where(path => Array.Exists(Extensions, extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))).Select(path => Path.Combine(root, path)))
            {
                if (new FileInfo(path).Length <= MAX_LENGTH) _guids.UnionWith(GuidPattern().Matches(File.ReadAllText(path)).Select(match => match.Groups[1].Value));
            }
        }

        [GeneratedRegex(@"(?:guid|GUID): ([0-9a-f]{32})")]
        private static partial Regex GuidPattern();

        public bool Contains(string guid) => _guids.Contains(guid);
    }
}
