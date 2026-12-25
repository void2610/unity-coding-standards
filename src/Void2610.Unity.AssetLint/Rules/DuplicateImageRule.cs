using System.Security.Cryptography;
using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 同じ絵を 2 つのファイルで持たない。差し替えるときに片方だけが古いまま残り、使っていれば両方がビルドに入る
    /// </summary>
    public sealed class DuplicateImageRule : ProjectRule
    {
        public override string Id => "VUA6045";

        public override IEnumerable<LintResult> Check(UnityProject project)
        {
            // 中身を全部読むと遅いので、長さが同じものだけを比べる
            var candidates = project.FindFiles(UnityProject.ImageExtensions).GroupBy(path => new FileInfo(project.Locate(path)).Length).Where(group => group.Count() > 1).SelectMany(group => group);
            foreach (var same in candidates.GroupBy(path => Hash(project.Locate(path))).Select(group => group.ToList()).Where(group => group.Count > 1))
            {
                foreach (var path in same.Skip(1)) yield return Report(path, 1, Path.GetFileNameWithoutExtension(path), $"{same[0]} と同じ絵です。1 つにまとめて、参照をそろえてください");
            }
        }

        private static string Hash(string file)
        {
            using var stream = File.OpenRead(file);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
    }
}
