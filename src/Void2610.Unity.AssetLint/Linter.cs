using Void2610.Unity.AssetLint.Model;
using Void2610.Unity.AssetLint.Rules;

namespace Void2610.Unity.AssetLint
{
    /// <summary>
    /// すべてのルールを、プロジェクトのすべての Prefab とシーンに当てる
    /// </summary>
    public sealed class Linter
    {
        /// <summary>要らなくなった例外を知らせる ID。Prefab とシーンではなく .editorconfig に出すので、ルールのクラスは無い</summary>
        public const string UNUSED_SUPPRESSION = "VUA6000";

        private const string EXCLUDED_OBJECTS = "excluded_objects";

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
            var unused = config.Suppressions.ToList();
            foreach (var path in project.AssetPaths)
            {
                foreach (var rule in _rules)
                {
                    var options = config.GetOptions(path, rule);
                    var excluded = options.GetNames(EXCLUDED_OBJECTS);
                    var isEnabled = config.IsEnabled(path, rule);
                    foreach (var diagnostic in rule.Check(project.Load(path), options).OrderBy(diagnostic => diagnostic.Line))
                    {
                        if (isEnabled && !excluded.Contains(diagnostic.ObjectName)) yield return new LintResult(path, rule.Id, diagnostic);
                        else unused.RemoveAll(suppression => suppression.RuleId == rule.Id && suppression.Covers(path, diagnostic.ObjectName));
                    }
                }
            }
            foreach (var suppression in unused)
            {
                var message = suppression.ObjectName is { } name ? $"'{name}' を {suppression.RuleId} から外す必要は、もうありません" : $"{suppression.RuleId} を切る必要は、もうありません";
                yield return new LintResult(suppression.Path, UNUSED_SUPPRESSION, new AssetDiagnostic(suppression.Line, suppression.ObjectName ?? "", $"{message}。例外を消してください"));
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
