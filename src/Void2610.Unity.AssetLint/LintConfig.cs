using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Void2610.Unity.AssetLint.Rules;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// ルールの重大度と例外を .editorconfig から読む。C# のルールと同じ書き方・同じ優先順位になるよう、解釈は Roslyn に任せる
    /// </summary>
    public sealed class LintConfig
    {
        private const string FILE_NAME = ".editorconfig";

        private readonly string _root;
        private readonly AnalyzerConfigSet _configs;

        public LintConfig(string root)
        {
            _root = root;
            // Library などの大きなフォルダを読まないよう、根と Assets の下だけを探す
            var files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), FILE_NAME, SearchOption.AllDirectories).Prepend(Path.Combine(root, FILE_NAME)).Where(File.Exists);
            _configs = AnalyzerConfigSet.Create(files.Select(file => AnalyzerConfig.Parse(File.ReadAllText(file), file)).ToList());
        }

        /// <summary>警告として出すか。severity が無ければ出し、none や suggestion なら出さない</summary>
        public bool IsEnabled(string assetPath, AssetRule rule)
        {
            return !OptionsOf(assetPath).TreeOptions.TryGetValue(rule.Id, out var severity) || severity is ReportDiagnostic.Warn or ReportDiagnostic.Error or ReportDiagnostic.Default;
        }

        /// <summary>例外として名前を挙げてあるオブジェクトか</summary>
        public bool IsExcluded(string assetPath, AssetRule rule, string objectName)
        {
            // Roslyn は名前の側だけを小文字にして持つ
            var key = $"dotnet_code_quality.{rule.Id}.excluded_objects".ToLowerInvariant();
            return OptionsOf(assetPath).AnalyzerOptions.TryGetValue(key, out var names) && names.Split(',', StringSplitOptions.TrimEntries).Contains(objectName);
        }

        private AnalyzerConfigOptionsResult OptionsOf(string assetPath) => _configs.GetOptionsForSourcePath(Path.Combine(_root, assetPath));
    }
}
