using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// どこからも使われていない Prefab と View を残さない。使う所が無くなった後も置いておくと、直す手間だけが掛かり続ける
    /// </summary>
    public sealed class UnusedPrefabRule : ProjectRule
    {
        public override string Id => "VUA6035";

        public override IEnumerable<LintResult> Check(UnityProject project)
        {
            foreach (var path in project.FindFiles(".prefab").Where(path => !project.IsReferenced(path) && !project.Code.HasLiteral(NameOf(path))))
                yield return Report(path, 1, NameOf(path), $"'{NameOf(path)}' は、どのアセットからもコードからも使われていません。消してください");
            foreach (var path in project.FindFiles("View.cs").Where(path => !project.IsReferenced(path) && project.LoadScript(path).IsAttachable && !project.Code.IsBaseOrAdded(NameOf(path))))
                yield return Report(path, 1, NameOf(path), $"{NameOf(path)} は、どの Prefab にもシーンにも付いていません。消してください");
        }

        private static string NameOf(string path) => Path.GetFileNameWithoutExtension(path);
    }
}
