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
            prefab.With(prefab.Add("BestFit", root), "Text", "m_FontData:\n    m_BestFit: 1");
            prefab.With(prefab.Add("FixedLegacy", root), "Text", "m_FontData:\n    m_BestFit: 0");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Auto", "A.prefab BestFit" }, project.Check("VUA6005"));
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
        public void uGUIに元からある文字も重なりを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Title", root), "Text").With(prefab.Add("Body", root), TEXT);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Title" }, project.Check("VUA6026"));
        }

        [Fact]
        public void 文字の部品を継承した自作の部品も文字として扱う()
        {
            var prefab = new PrefabText();
            var back = prefab.Add("Back", prefab.Add("Root"));
            prefab.With(back, "Image", "m_Color: {r: 1, g: 1, b: 1, a: 1}");
            prefab.With(prefab.Add("Title", back), TEXT).With(prefab.Add("Body", back, position: "10, 0"), GUID);

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/PassageText.cs", "public class PassageText : UnityEngine.UI.Text { }", GUID);
            Assert.Equal(new[] { "A.prefab Title" }, project.Check("VUA6026"));
            Assert.Equal(new[] { "A.prefab Body" }, project.Check("VUA6027"));
        }

        [Fact]
        public void 入力欄の文字と案内は同時に出ないので対象外()
        {
            var prefab = new PrefabText();
            var field = prefab.Add("Field", prefab.Add("Root"));
            prefab.With(prefab.Add("Input", field), "Text", "", out var text).With(prefab.Add("Placeholder", field), "Text", "", out var placeholder).With(prefab.Add("Unit", field), "Text");
            prefab.With(field, "InputField", $"m_TextComponent: {{fileID: {text}}}\n  m_Placeholder: {{fileID: {placeholder}}}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Input", "A.prefab Placeholder" }, project.Check("VUA6026"));
        }

        [Theory]
        [InlineData("1", new string[0])]
        [InlineData("0.5", new[] { "A.prefab Under" })]
        public void 間に濃い画像が挟まる文字は対象外(string alpha, string[] expected)
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Under", root), TEXT);
            var popup = prefab.Add("Popup", root);
            prefab.With(prefab.Add("Back", popup), "Image", $"m_Color: {{r: 0, g: 0, b: 0, a: {alpha}}}");
            prefab.With(prefab.Add("Over", popup), TEXT);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(expected, project.Check("VUA6026"));
        }

        [Fact]
        public void 部品の中で重なる文字は部品の側でだけ検出()
        {
            var source = new PrefabText();
            var root = source.Add("Panel");
            source.With(source.Add("Title", root), TEXT);
            source.With(source.Add("Body", root), TEXT);
            var parent = new PrefabText();
            parent.AddInstance(GUID, parent.Add("Root"), (root, "m_AnchoredPosition.x", "10"));

            using var project = new TempProject().Add("Assets/Panel.prefab", source, GUID).Add("Assets/A.prefab", parent);
            Assert.Equal(new[] { "Panel.prefab Title" }, project.Check("VUA6026"));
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
