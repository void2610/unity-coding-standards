using System.Buffers.Binary;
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

        /// <summary>1 枚の絵として取り込んだ PNG を置く。中身は大きさを書いた先頭だけ</summary>
        public TempProject AddImage(string path, int width, int height, string guid, int border = 0)
        {
            Add(path, "", guid);
            var header = new byte[26];
            new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }.CopyTo(header, 0);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(16), width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(20), height);
            File.WriteAllBytes(Path.Combine(_root, path), header);
            File.AppendAllText(Path.Combine(_root, path + ".meta"), $"TextureImporter:\n  spriteMode: 1\n  spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}\n");
            return this;
        }

        /// <summary>本体の無い .meta だけを置く</summary>
        public TempProject AddOrphanMeta(string path, string guid)
        {
            AddImage(path, 1, 1, guid);
            File.Delete(Path.Combine(_root, path));
            return this;
        }

        /// <summary>そのルールの違反を「ファイル名 オブジェクト名」の形で返す</summary>
        public string[] Check(string ruleId) => Run(ruleId).Select(result => $"{Path.GetFileName(result.Path)} {result.Diagnostic.ObjectName}").ToArray();

        /// <summary>そのルールの違反の、直し方まで書いた文を返す</summary>
        public string[] CheckMessages(string ruleId) => Run(ruleId).Select(result => result.Diagnostic.Message).ToArray();

        private IEnumerable<LintResult> Run(string ruleId) => Linter.CreateDefault().Run(new UnityProject(_root), new LintConfig(_root)).Where(result => result.RuleId == ruleId);

        public void Dispose() => Directory.Delete(_root, true);
    }
}
