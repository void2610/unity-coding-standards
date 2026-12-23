using Void2610.Unity.AssetLint.Model;
using Void2610.Unity.AssetLint.Rules;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// すべてのルールを、プロジェクトのすべての Prefab とシーンに当てる
    /// </summary>
    public sealed class Linter
    {
        private readonly IReadOnlyList<AssetRule> _rules;

        public Linter(IEnumerable<AssetRule> rules) => _rules = rules.OrderBy(rule => rule.Id, StringComparer.Ordinal).ToList();

        /// <summary>このアセンブリにあるルールを全部使う</summary>
        public static Linter CreateDefault()
        {
            var types = typeof(AssetRule).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(AssetRule)) && !type.IsAbstract);
            return new Linter(types.Select(type => (AssetRule)Activator.CreateInstance(type)!));
        }

        public IEnumerable<LintResult> Run(UnityProject project, LintConfig config)
        {
            foreach (var path in project.AssetPaths)
            {
                foreach (var rule in _rules.Where(rule => config.IsEnabled(path, rule)))
                {
                    foreach (var diagnostic in rule.Check(project.Load(path)).Where(diagnostic => !config.IsExcluded(path, rule, diagnostic.ObjectName)).OrderBy(diagnostic => diagnostic.Line))
                        yield return new LintResult(path, rule.Id, diagnostic);
                }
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
