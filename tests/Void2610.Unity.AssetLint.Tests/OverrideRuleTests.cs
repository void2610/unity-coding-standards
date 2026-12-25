using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 入れ子の Prefab の上書き (VUA6040・VUA6041)
    /// </summary>
    public class OverrideRuleTests
    {
        private const string BASE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string MIDDLE = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        [Fact]
        public void 元のPrefabに無いものを指す上書きを検出()
        {
            var source = new PrefabText();
            var label = source.Add("Label", source.Add("Button"));
            var middle = new PrefabText();
            var instance = middle.AddInstance(BASE, middle.Add("Window"), (label, "m_SizeDelta.x", "10"), (12345, "m_SizeDelta.x", "20"), (12345, "m_SizeDelta.y", "30"));
            var scene = new PrefabText();
            // 入れ子の奥にあるものは、式で決まる ID で指す
            scene.AddInstance(MIDDLE, 0, (PrefabText.LocalId(instance, label), "m_SizeDelta.y", "10"), (67890, "m_SizeDelta.y", "10"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Window.prefab", middle, MIDDLE).Add("Assets/Main.unity", scene);
            Assert.Equal(new[] { "Main.unity Window", "Window.prefab Button" }, project.Check("VUA6040"));
        }

        [Fact]
        public void シーンで中の値を変えていれば検出し_根と配線は対象外()
        {
            var source = new PrefabText();
            var root = source.Add("Window");
            var frame = source.Add("Frame", root, size: "1920, 1080");
            var title = source.Add("Title", root);
            var balloon = source.Add("Balloon", root);
            source.With(balloon, "ContentSizeFitter");
            source.With(title, "TextMeshProUGUI", "m_text: Title\n  m_TextStyleHashCode: 0", out var text).With(title, BASE, "target: {fileID: 0}", out var view);
            var scene = new PrefabText();
            var target = scene.Add("Target", scene.Add("Canvas"));
            scene.AddInstance(MIDDLE, 0, (root, "m_SizeDelta.x", "50"), (balloon, "m_SizeDelta.y", "120"), (frame, "m_SizeDelta.x", "1820"), (frame, "m_SizeDelta.y", "1080.0001"), (text, "m_text", "Title"), (text, "m_TextStyleHashCode", "5"), (view, "target.fileID", target.ToString()));

            using var project = new TempProject().Add("Assets/Window.prefab", source, MIDDLE).Add("Assets/Main.unity", scene);
            Assert.Equal(new[] { "Main.unity Frame" }, project.Check("VUA6041"));
        }

        [Fact]
        public void Prefabどうしの上書きは対象外()
        {
            var source = new PrefabText();
            var label = source.Add("Label", source.Add("Button"));
            var parent = new PrefabText();
            parent.AddInstance(BASE, parent.Add("Window"), (label, "m_SizeDelta.x", "10"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Window.prefab", parent);
            Assert.Empty(project.Check("VUA6041"));
        }
    }
}
