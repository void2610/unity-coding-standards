using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 一時フォルダに置いた Unity プロジェクト。本番と同じ入口で調べる
    /// </summary>
    internal sealed class TempProject : IDisposable
    {
        private readonly string _root = Directory.CreateTempSubdirectory("asset-lint-").FullName;

        public TempProject() => Directory.CreateDirectory(Path.Combine(_root, "Assets"));

        public TempProject Add(string path, object content, string? guid = null)
        {
            var file = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content.ToString());
            if (guid != null) File.WriteAllText(file + ".meta", $"fileFormatVersion: 2\nguid: {guid}\n");
            return this;
        }

        /// <summary>違反を「ファイル名 ルール オブジェクト名」の形で返す</summary>
        public string[] Check()
        {
            var results = Linter.CreateDefault().Run(new UnityProject(_root), new LintConfig(_root));
            return results.Select(result => $"{Path.GetFileName(result.Path)} {result.RuleId} {result.Diagnostic.ObjectName}").ToArray();
        }

        public void Dispose() => Directory.Delete(_root, true);
    }
}
