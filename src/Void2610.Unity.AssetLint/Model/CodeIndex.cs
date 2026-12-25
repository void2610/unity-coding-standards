using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// プロジェクトのすべての C# の中身。アセットを名前で読み込んでいる所などを探す
    /// </summary>
    internal sealed partial class CodeIndex
    {
        private readonly List<string> _texts;

        // 説明の中に名前が出てくるだけのものは、使っていることにならない
        public CodeIndex(IEnumerable<string> texts) => _texts = texts.Select(text => CommentPattern().Replace(text, "")).ToList();

        [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
        private static partial Regex CommentPattern();

        /// <summary>文字列の中に、その名前が出てくるか</summary>
        public bool HasLiteral(string name) => Matches(name, $@"""[^""\r\n]*(?<!\w){Regex.Escape(name)}(?!\w)[^""\r\n]*""");

        /// <summary>そのクラスを継承しているか、AddComponent で付けている所があるか</summary>
        public bool IsBaseOrAdded(string typeName) => Matches(typeName, $@"(?::\s*|AddComponent<){Regex.Escape(typeName)}(?!\w)");

        // 正規表現は遅いので、名前が出てくるものだけに当てる
        private bool Matches(string name, string pattern) => _texts.Exists(text => text.Contains(name, StringComparison.Ordinal) && Regex.IsMatch(text, pattern));
    }
}
