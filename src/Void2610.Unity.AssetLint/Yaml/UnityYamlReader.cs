using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Yaml
{
    /// <summary>
    /// .prefab と .unity を読む。Unity の YAML は独自のタグを使い、ふつうの YAML の読み手では読めないので、Unity が書き出す形だけを読む
    /// </summary>
    public static partial class UnityYamlReader
    {
        [GeneratedRegex(@"^--- !u!(\d+) &(-?\d+)( stripped)?")]
        private static partial Regex HeaderPattern();

        public static IReadOnlyList<UnityObject> Read(string text)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            var objects = new List<UnityObject>();
            for (var i = 0; i < lines.Length; i++)
            {
                var header = HeaderPattern().Match(lines[i]);
                if (!header.Success) continue;

                var end = i + 1;
                while (end < lines.Length && !lines[end].StartsWith("--- ", StringComparison.Ordinal)) end++;
                // 見出しの次の行は型の名前 (RectTransform: など) なので、その下から読む
                var values = new BlockReader(lines, i + 2, end).Read();
                objects.Add(new UnityObject(int.Parse(header.Groups[1].Value), long.Parse(header.Groups[2].Value), header.Groups[3].Success, i + 1, values));
                i = end - 1;
            }
            return objects;
        }
    }
}
