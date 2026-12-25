using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ファイル 1 つでは決められず、プロジェクト全体を見渡すルール。Prefab とシーンのほか、スクリプトや画像の違反も出せる
    /// </summary>
    public abstract class ProjectRule : LintRule
    {
        public abstract IEnumerable<LintResult> Check(UnityProject project);

        /// <param name="path">違反のあるファイル。例外は、このファイルの見出しに書く</param>
        /// <param name="objectName">違反しているものの名前。例外の指定に使う</param>
        protected LintResult Report(string path, int line, string objectName, string message) => new(path, Id, new AssetDiagnostic(line, objectName, message));
    }
}
