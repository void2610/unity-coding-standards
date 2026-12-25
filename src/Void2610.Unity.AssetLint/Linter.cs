using Void2610.Unity.AssetLint.Model;
using Void2610.Unity.AssetLint.Rules;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// すべてのルールを、プロジェクトのすべてのファイルに当てる
    /// </summary>
    public sealed class Linter
    {
        /// <summary>要らなくなった例外を知らせる ID。Prefab とシーンではなく .editorconfig に出すので、ルールのクラスは無い</summary>
        public const string UNUSED_SUPPRESSION = "VUA6000";

        private readonly IReadOnlyList<AssetRule> _assetRules;
        private readonly IReadOnlyList<ProjectRule> _projectRules;

        public Linter(IEnumerable<LintRule> rules)
        {
            var sorted = rules.OrderBy(rule => rule.Id, StringComparer.Ordinal).ToList();
            _assetRules = sorted.OfType<AssetRule>().ToList();
            _projectRules = sorted.OfType<ProjectRule>().ToList();
        }

        /// <summary>このアセンブリにあるルールを全部使う</summary>
        public static Linter CreateDefault()
        {
            var types = typeof(LintRule).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(LintRule)) && !type.IsAbstract);
            return new Linter(types.Select(type => (LintRule)Activator.CreateInstance(type)!));
        }

        public IEnumerable<LintResult> Run(UnityProject project, LintConfig config)
        {
            var unused = config.Suppressions.ToList();
            foreach (var result in FindAll(project, config))
            {
                if (!config.Hides(result)) yield return result;
                else unused.RemoveAll(suppression => suppression.RuleId == result.RuleId && suppression.Covers(result.Path, result.Diagnostic.ObjectName));
            }
            foreach (var suppression in unused)
            {
                var message = suppression.ObjectName is { } name ? $"'{name}' を {suppression.RuleId} から外す必要は、もうありません" : $"{suppression.RuleId} を切る必要は、もうありません";
                yield return new LintResult(suppression.Path, UNUSED_SUPPRESSION, new AssetDiagnostic(suppression.Line, suppression.ObjectName ?? "", $"{message}。例外を消してください"));
            }
        }

        // 例外で隠すものも含めて返す
        private IEnumerable<LintResult> FindAll(UnityProject project, LintConfig config)
        {
            foreach (var path in project.AssetPaths)
            {
                foreach (var rule in _assetRules)
                {
                    foreach (var diagnostic in rule.Check(project.Load(path), config.GetOptions(path, rule.Id)).OrderBy(diagnostic => diagnostic.Line)) yield return new LintResult(path, rule.Id, diagnostic);
                }
            }
            foreach (var rule in _projectRules)
            {
                foreach (var result in rule.Check(project).OrderBy(result => result.Path, StringComparer.Ordinal).ThenBy(result => result.Diagnostic.Line)) yield return result;
            }
        }
    }

    /// <summary>どのファイルが、どのルールに反したか</summary>
    public sealed record LintResult(string Path, string RuleId, AssetDiagnostic Diagnostic)
    {
        // dotnet format と同じ形にして、同じ検索で拾えるようにする
        public override string ToString() => $"{Path}({Diagnostic.Line},1): warning {RuleId}: {Diagnostic.Message}";
    }
}
