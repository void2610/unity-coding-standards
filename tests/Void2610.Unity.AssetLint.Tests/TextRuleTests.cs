using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 文字の自動サイズ (VUA6005)
    /// </summary>
    public class TextRuleTests
    {
        private const string GUID = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        [Fact]
        public void 自動サイズの文字を検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Auto", root), "TextMeshProUGUI", "m_enableAutoSizing: 1");
            prefab.With(prefab.Add("Fixed", root), "TextMeshProUGUI", "m_enableAutoSizing: 0");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab VUA6005 Auto" }, project.Check());
        }

        [Fact]
        public void 置いた側で変えていれば置いた側で検出()
        {
            var source = new PrefabText();
            source.With(source.Add("Label"), "TextMeshProUGUI", "m_enableAutoSizing: 0", out var text);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(GUID, root);
            parent.AddInstance(GUID, root, (text, "m_enableAutoSizing", "1"));

            using var project = new TempProject().Add("Assets/Label.prefab", source, GUID).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab VUA6005 Label" }, project.Check());
        }
    }
}
