using Microsoft.CodeAnalysis;
using Void2610.Unity.AssetLint.Rules;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// ルールの重大度と設定を .editorconfig から読む。C# のルールと同じ書き方・同じ優先順位になるよう、解釈は Roslyn に任せる
    /// </summary>
    public sealed class LintConfig
    {
        private const string FILE_NAME = ".editorconfig";
        private const string EXCLUDED_OBJECTS = "excluded_objects";

        /// <summary>プロジェクトが Assets の下に書いた例外。根の .editorconfig は、全プロジェクトで共有する設定なので含まない</summary>
        public IReadOnlyList<Suppression> Suppressions { get; }

        private readonly string _root;
        private readonly AnalyzerConfigSet _configs;

        public LintConfig(string root)
        {
            _root = root;
            // Library などの大きなフォルダを読まないよう、根と Assets の下だけを探す
            var files = Directory.EnumerateFiles(Path.Combine(root, "Assets"), FILE_NAME, SearchOption.AllDirectories).ToList();
            Suppressions = files.SelectMany(file => Suppression.Read(root, file)).ToList();
            _configs = AnalyzerConfigSet.Create(files.Prepend(Path.Combine(root, FILE_NAME)).Where(File.Exists).Select(file => AnalyzerConfig.Parse(File.ReadAllText(file), file)).ToList());
        }

        public RuleOptions GetOptions(string path, string ruleId) => new(ruleId, Find(path).AnalyzerOptions);

        /// <summary>例外として隠すか。ルールごと切っているか、オブジェクトの名前を挙げていれば隠す</summary>
        public bool Hides(LintResult result) => !IsEnabled(result.Path, result.RuleId) || GetOptions(result.Path, result.RuleId).GetNames(EXCLUDED_OBJECTS).Contains(result.Diagnostic.ObjectName);

        // severity が無ければ出し、none や suggestion なら出さない
        private bool IsEnabled(string path, string ruleId)
        {
            return !Find(path).TreeOptions.TryGetValue(ruleId, out var severity) || severity is ReportDiagnostic.Warn or ReportDiagnostic.Error or ReportDiagnostic.Default;
        }

        private AnalyzerConfigOptionsResult Find(string path) => _configs.GetOptionsForSourcePath(Path.Combine(_root, path));
    }
}
