using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// .editorconfig に書いた例外 1 つ。どのファイルに掛かるかの解釈は Roslyn に任せる
    /// </summary>
    public sealed partial class Suppression
    {
        // 見出しだけの設定に入れておき、掛かるファイルかどうかを見分ける
        private const string MARKER = "is_covered";

        /// <summary>書いてある .editorconfig。プロジェクトの根からのパス</summary>
        public string Path { get; }
        public int Line { get; }
        public string RuleId { get; }

        /// <summary>外すオブジェクトの名前。ルールごと切っていれば null</summary>
        public string? ObjectName { get; }

        private readonly string _root;
        private readonly AnalyzerConfigSet _section;

        private Suppression(string root, string path, int line, string ruleId, string? objectName, AnalyzerConfigSet section)
        {
            _root = root;
            _section = section;
            Path = path;
            Line = line;
            RuleId = ruleId;
            ObjectName = objectName;
        }

        [GeneratedRegex(@"^\s*\[.+\]")]
        private static partial Regex SectionPattern();

        [GeneratedRegex(@"^\s*dotnet_diagnostic\.(VUA6\d{3})\.severity\s*=\s*(?:none|silent|suggestion)\s*(?:[#;].*)?$")]
        private static partial Regex SeverityPattern();

        [GeneratedRegex(@"^\s*dotnet_code_quality\.(VUA6\d{3})\.excluded_objects\s*=\s*(.+?)\s*(?:[#;].*)?$")]
        private static partial Regex ExcludedObjectsPattern();

        /// <summary>そのファイルの、その名前のオブジェクトを外しているか</summary>
        public bool Covers(string assetPath, string objectName) => (ObjectName ?? objectName) == objectName && _section.GetOptionsForSourcePath(System.IO.Path.Combine(_root, assetPath)).AnalyzerOptions.ContainsKey(MARKER);

        internal static IEnumerable<Suppression> Read(string root, string file)
        {
            var path = System.IO.Path.GetRelativePath(root, file).Replace('\\', '/');
            var lines = File.ReadAllLines(file);
            var section = AnalyzerConfigSet.Create(Array.Empty<AnalyzerConfig>());
            for (var i = 0; i < lines.Length; i++)
            {
                if (SectionPattern().IsMatch(lines[i])) section = AnalyzerConfigSet.Create(new[] { AnalyzerConfig.Parse($"{lines[i]}\n{MARKER} = true\n", file) });

                if (SeverityPattern().Match(lines[i]) is { Success: true } severity) yield return new Suppression(root, path, i + 1, severity.Groups[1].Value, null, section);
                if (ExcludedObjectsPattern().Match(lines[i]) is not { Success: true } excluded) continue;

                foreach (var name in excluded.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) yield return new Suppression(root, path, i + 1, excluded.Groups[1].Value, name, section);
            }
        }
    }
}
