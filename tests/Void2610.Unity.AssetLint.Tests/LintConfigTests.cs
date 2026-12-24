using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Rules;
using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    public class LintConfigTests
    {
        private const string README = "README.md";
        private const string SKILL = "plugins/unity-standards/skills/unity-coding-standards/SKILL.md";

        [Fact]
        public void フォルダごとの設定が根の設定より優先する()
        {
            var prefab = new PrefabText();
            prefab.Add("Root", min: "0, 0", max: "1, 1");

            using var project = new TempProject()
                .Add(".editorconfig", "root = true\n[*.{prefab,unity}]\ndotnet_diagnostic.VUA6001.severity = warning\n")
                .Add("Assets/.editorconfig", "# 借りた素材は直さない\n[Plugins/**]\ndotnet_diagnostic.VUA6001.severity = none\n")
                .Add("Assets/Plugins/A.prefab", prefab).Add("Assets/B.prefab", prefab);
            Assert.Equal(new[] { "B.prefab Root" }, project.Check("VUA6001"));
        }

        [Fact]
        public void 名前を挙げたオブジェクトだけを例外にする()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.Add("Label", root, "0, 0", "1, 1");
            prefab.Add("Icon", root, "0, 0", "1, 1");

            using var project = new TempProject()
                .Add("Assets/.editorconfig", "[Button.prefab]\n# 置く側でボタンの幅が変わるので、文字を追従させる\ndotnet_code_quality.VUA6001.excluded_objects = Label, Text\n")
                .Add("Assets/Button.prefab", prefab).Add("Assets/Other.prefab", prefab);
            Assert.Equal(new[] { "Button.prefab Icon", "Other.prefab Label", "Other.prefab Icon" }, project.Check("VUA6001"));
        }

        [Fact]
        public void 当たるものの無い例外を検出()
        {
            var prefab = new PrefabText();
            prefab.Add("Label", prefab.Add("Root"), "0, 0", "1, 1");

            using var project = new TempProject().Add("Assets/Button.prefab", prefab).Add("Assets/.editorconfig", """
                [Button.prefab]
                dotnet_code_quality.VUA6001.excluded_objects = Icon, Label # 文字を追従させる
                dotnet_diagnostic.VUA6002.severity = none

                [Other.prefab]
                dotnet_diagnostic.VUA6001.severity = none
                """);
            // 名前が無いのは、ルールごと切っている例外
            Assert.Equal(new[] { ".editorconfig Icon", ".editorconfig ", ".editorconfig " }, project.Check(Linter.UNUSED_SUPPRESSION));
        }

        [Fact]
        public void すべてのルールが設定と文書に載っている()
        {
            var ids = typeof(AssetRule).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(AssetRule)) && !type.IsAbstract).Select(type => ((AssetRule)Activator.CreateInstance(type)!).Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());

            Assert.Equal(ids.Order(), FindIds(ReadFile("config/.editorconfig")));
            // 例外そのものの検査は、Prefab とシーンの設定では切れない
            foreach (var path in new[] { README, SKILL }) Assert.Equal(ids.Append(Linter.UNUSED_SUPPRESSION).Order(), FindIds(ReadFile(path)));
        }

        [Fact]
        public void ルールの一覧が_READMEとスキルで同じ()
        {
            Assert.Equal(FindRows(ReadFile(README)), FindRows(ReadFile(SKILL)));
        }

        private static IEnumerable<string> FindIds(string text) => Regex.Matches(text, @"VUA6\d{3}").Select(match => match.Value).Distinct().Order();

        private static IEnumerable<string> FindRows(string text) => Regex.Matches(text, @"^\| VUA\d{4} \|.*$", RegexOptions.Multiline).Select(match => match.Value);

        private static string ReadFile(string path) => File.ReadAllText(Path.Combine(FindRepositoryRoot(), path));

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(directory!.FullName, "config", ".editorconfig"))) directory = directory.Parent;
            return directory.FullName;
        }
    }
}
