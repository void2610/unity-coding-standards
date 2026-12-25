using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// シーンの置き方 (VUA6014・VUA6015・VUA6016) と、入力・奥行き (VUA6013・VUA6022・VUA6024)
    /// </summary>
    public class ScreenRuleTests
    {
        private const string SOURCE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string HANDLER = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        [Fact]
        public void シーンに直接組んだUIを検出()
        {
            var source = new PrefabText();
            source.With(source.Add("Title"), "Image");
            var scene = new PrefabText();
            var canvas = scene.Add("Canvas");
            scene.With(canvas, "Canvas");
            scene.AddInstance(SOURCE, canvas);
            scene.With(scene.Add("Background", canvas), "Image");
            scene.With(scene.Add("Caption", canvas), "Text");
            scene.Add("Container", canvas);

            using var project = new TempProject().Add("Assets/Title.prefab", source, SOURCE).Add("Assets/A.unity", scene);
            Assert.Equal(new[] { "A.unity Background", "A.unity Caption" }, project.Check("VUA6014"));
        }

        [Fact]
        public void 二つ目のCanvasを検出し_中のCanvasと世界に置くCanvasは対象外()
        {
            var scene = new PrefabText();
            var main = scene.Add("Canvas");
            scene.With(main, "Canvas", "m_RenderMode: 1");
            scene.With(scene.Add("Nested", main), "Canvas", "m_RenderMode: 1");
            scene.With(scene.Add("Overlay"), "Canvas", "m_RenderMode: 0");
            scene.With(scene.Add("Hp"), "Canvas", "m_RenderMode: 2");

            using var project = new TempProject().Add("Assets/A.unity", scene);
            Assert.Equal(new[] { "A.unity Overlay" }, project.Check("VUA6015"));
        }

        [Theory]
        [InlineData("m_UiScaleMode: 1\n  m_ReferenceResolution: {x: 1920, y: 1080}", 0)]
        [InlineData("m_UiScaleMode: 1\n  m_ReferenceResolution: {x: 800, y: 600}", 1)]
        [InlineData("m_UiScaleMode: 0\n  m_ReferenceResolution: {x: 1920, y: 1080}", 1)]
        public void 基準の違うCanvasScalerを検出(string properties, int violations)
        {
            var scene = new PrefabText();
            scene.With(scene.Add("Canvas"), "CanvasScaler", properties);

            using var project = new TempProject().Add("Assets/A.unity", scene);
            Assert.Equal(violations, project.Check("VUA6016").Length);
        }

        [Theory]
        [InlineData("m_Alpha: 0\n  m_Interactable: 1\n  m_BlocksRaycasts: 0", 1)]
        [InlineData("m_Alpha: 0\n  m_Interactable: 0\n  m_BlocksRaycasts: 1", 1)]
        [InlineData("m_Alpha: 0\n  m_Interactable: 0\n  m_BlocksRaycasts: 0", 0)]
        [InlineData("m_Alpha: 1\n  m_Interactable: 1\n  m_BlocksRaycasts: 1", 0)]
        public void 透明なのに入力を受けるCanvasGroupを検出(string properties, int violations)
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Window"), "CanvasGroup", properties);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(violations, project.Check("VUA6013").Length);
        }

        [Fact]
        public void 奥行きのあるUIを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.Add("Far", root, z: 90);
            prefab.Add("Flat", root);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Far" }, project.Check("VUA6022"));
        }

        [Fact]
        public void 操作を受けない画像のRaycastTargetを検出()
        {
            const string on = "m_RaycastTarget: 1";
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Decoration", root), "Image", on);
            prefab.With(prefab.Add("Off", root), "Image", "m_RaycastTarget: 0");
            var button = prefab.Add("Button", root);
            prefab.With(button, "Image", on).With(button, "Button", "m_Navigation:\n    m_Mode: 3");
            prefab.With(prefab.Add("Label", button), "TextMeshProUGUI", on);
            var zone = prefab.Add("Zone", root);
            prefab.With(zone, "Image", on).With(zone, HANDLER);

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/DropZone.cs", "public class DropZone : MonoBehaviour, IDropHandler { }", HANDLER);
            Assert.Equal(new[] { "A.prefab Decoration" }, project.Check("VUA6024"));
        }
    }
}
