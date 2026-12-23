using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 文字の大きさ (VUA6005)・フォント (VUA6017)・重なり (VUA6026)・はみ出し (VUA6027)
    /// </summary>
    public class TextRuleTests
    {
        private const string GUID = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string TEXT = "TextMeshProUGUI";

        [Fact]
        public void 自動サイズの文字を検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Auto", root), TEXT, "m_enableAutoSizing: 1");
            prefab.With(prefab.Add("Fixed", root), TEXT, "m_enableAutoSizing: 0");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Auto" }, project.Check("VUA6005"));
        }

        [Fact]
        public void 置いた側で変えていれば置いた側で検出()
        {
            var source = new PrefabText();
            source.With(source.Add("Label"), TEXT, "m_enableAutoSizing: 0", out var text);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(GUID, root);
            parent.AddInstance(GUID, root, (text, "m_enableAutoSizing", "1"));

            using var project = new TempProject().Add("Assets/Label.prefab", source, GUID).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab Label" }, project.Check("VUA6005"));
        }

        [Fact]
        public void 決めたもの以外のフォントと空のフォントを検出()
        {
            const string other = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            void Add(string name, string font) => prefab.With(prefab.Add(name, root), TEXT, $"m_fontAsset: {font}\n  m_fontSize: 20");
            Add("Allowed", $"{{fileID: 11400000, guid: {GUID}, type: 2}}");
            Add("Other", $"{{fileID: 11400000, guid: {other}, type: 2}}");
            Add("Empty", "{fileID: 0}");

            using var project = new TempProject().Add("Assets/Main SDF.asset", "", GUID).Add("Assets/Other SDF.asset", "", other).Add("Assets/A.prefab", prefab)
                .Add("Assets/.editorconfig", "[*.prefab]\ndotnet_code_quality.VUA6017.allowed_fonts = Main SDF, Title SDF\n");
            Assert.Equal(new[] { "A.prefab Other", "A.prefab Empty" }, project.Check("VUA6017"));
        }

        [Fact]
        public void 重なった文字を検出し_隠れているものとシーンは対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            // 枠はどれも 100×50
            foreach (var (name, y, active) in new[] { ("Title", 0, true), ("Body", -30, true), ("Footer", -80, true), ("Hidden", 0, false) })
                prefab.With(prefab.Add(name, root, position: $"0, {y}", active: active), TEXT);

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/B.unity", prefab);
            Assert.Equal(new[] { "A.prefab Title" }, project.Check("VUA6026"));
        }

        [Fact]
        public void 下の画像からはみ出した文字を検出()
        {
            var prefab = new PrefabText();
            var back = prefab.Add("Back", prefab.Add("Root"));
            prefab.With(back, "Image", "m_Color: {r: 1, g: 1, b: 1, a: 1}");
            prefab.With(prefab.Add("Inside", back), TEXT);
            prefab.With(prefab.Add("Outside", prefab.Add("Group", back, position: "10, 0"), position: "5, 0"), TEXT);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Outside" }, project.Check("VUA6027"));
        }
    }
}
