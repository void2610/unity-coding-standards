using System.Diagnostics;
using Void2610.Unity.AssetLint;
using Void2610.Unity.AssetLint.Model;

const string VERIFY = "--verify-no-changes";

if (args.Length > 1 || args.Length == 1 && args[0] != VERIFY)
{
    Console.Error.WriteLine($"使い方: Unity プロジェクトの根で実行する。引数は無しか {VERIFY}");
    return 1;
}
var root = Directory.GetCurrentDirectory();
if (!Directory.Exists(Path.Combine(root, "Assets")))
{
    Console.Error.WriteLine("error: Assets が見つかりません。Unity プロジェクトの根で実行してください。");
    return 1;
}

var stopwatch = Stopwatch.StartNew();
var project = new UnityProject(root);
var results = Linter.CreateDefault().Run(project, new LintConfig(root)).ToList();
foreach (var result in results) Console.WriteLine(result);

var verifies = args.Length == 1;
if (!verifies)
{
    // 直し方は人が決めるので、dotnet format の自動で直せないルールと同じ文で知らせる
    foreach (var id in results.Select(result => result.RuleId).Distinct()) Console.WriteLine($"Unable to fix {id}. No associated code fix found.");
}
Console.WriteLine($"Checked {project.AssetPaths.Count} prefabs and scenes in {stopwatch.ElapsedMilliseconds}ms. {results.Count} violations.");
return verifies && results.Count > 0 ? 2 : 0;
