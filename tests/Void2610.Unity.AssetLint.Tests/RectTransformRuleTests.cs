using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// アンカー (VUA6001) とピボット (VUA6002)
    /// </summary>
    public class RectTransformRuleTests
    {
        private const string ANCHOR = "VUA6001";
        private const string PIVOT = "VUA6002";
        private const string BASE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string MIDDLE = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        [Fact]
        public void 中央に無いアンカーとピボットを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.Add("Stretched", root, "0, 0", "1, 1");
            prefab.Add("Corner", root, "0, 1", "0, 1");
            prefab.Add("Bottom", root, pivot: "0.5, 0");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Stretched", "A.prefab Corner" }, project.Check(ANCHOR));
            Assert.Equal(new[] { "A.prefab Bottom" }, project.Check(PIVOT));
        }

        [Fact]
        public void ほかの部品が動かすものは対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            var row = prefab.Add("Row", root);
            prefab.With(row, "HorizontalLayoutGroup");
            prefab.Add("Item", row, "0, 1", "0, 1");
            var free = prefab.Add("Free", row, "0, 1", "0, 1");
            prefab.With(free, "LayoutElement", "m_IgnoreLayout: 1");
            var slider = prefab.Add("Slider", root);
            var area = prefab.Add("Area", slider);
            var fill = prefab.Add("Fill", area, "0, 0", "1, 1");
            prefab.With(slider, "Slider", $"m_FillRect: {{fileID: {fill}}}");
            var scroll = prefab.Add("Scroll", root);
            var content = prefab.Add("Content", scroll, "0, 1", "1, 1", "0.5, 1");
            prefab.With(scroll, "ScrollRect", $"m_Content: {{fileID: {content}}}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Free" }, project.Check(ANCHOR));
        }

        [Fact]
        public void 中に置いたCanvasは対象で_いちばん外のCanvasは対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Inner", root, "0, 0", "1, 1"), "Canvas", "m_RenderMode: 0");
            var overlay = new PrefabText();
            overlay.With(overlay.Add("Overlay", min: "0, 0", max: "0, 0"), "Canvas", "m_RenderMode: 0");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/Overlay.prefab", overlay);
            Assert.Equal(new[] { "A.prefab Inner" }, project.Check(ANCHOR));
        }

        [Theory]
        [InlineData(0, 2)]
        [InlineData(2, 0)]
        public void ScrollRectが長さを決めるスクロールバーは対象外(int visibility, int violations)
        {
            var prefab = new PrefabText();
            var scroll = prefab.Add("Scroll");
            var bar = prefab.Add("Bar", scroll, "1, 0", "1, 1");
            prefab.Add("Sliding Area", bar, "0, 0", "1, 1");
            prefab.With(bar, "Scrollbar", "", out var id);
            prefab.With(scroll, "ScrollRect", $"m_VerticalScrollbar: {{fileID: {id}}}\n  m_VerticalScrollbarVisibility: {visibility}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(violations, project.Check(ANCHOR).Length);
        }

        [Fact]
        public void 入れ子のPrefabは上書きした側で検出()
        {
            var source = new PrefabText();
            var button = source.Add("Button");
            var label = source.Add("Label", button);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            // 1 つ目は上書き無し、2 つ目は関係の無い上書きだけ、3 つ目は右端だけを伸ばす
            parent.AddInstance(BASE, root);
            parent.AddInstance(BASE, root, (label, "m_SizeDelta.x", "300"));
            parent.AddInstance(BASE, root, (label, "m_AnchorMax.x", "1"), (button, "m_Pivot.x", "0"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab Label" }, project.Check(ANCHOR));
            Assert.Equal(new[] { "Parent.prefab Button" }, project.Check(PIVOT));
        }

        [Fact]
        public void 元のPrefabの違反は元の側だけで検出()
        {
            var source = new PrefabText();
            var button = source.Add("Button");
            var label = source.Add("Label", button, "0, 0", "1, 1");
            var parent = new PrefabText();
            parent.AddInstance(BASE, parent.Add("Root"), (label, "m_SizeDelta.x", "300"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Button.prefab Label" }, project.Check(ANCHOR));
        }

        [Fact]
        public void 置いたPrefabの根に書き写された_元と同じ値は元の側だけで検出()
        {
            var source = new PrefabText();
            var row = source.Add("Row", min: "0, 1", max: "0, 1", pivot: "0, 1");
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(BASE, root, (row, "m_AnchorMin.x", "0"), (row, "m_AnchorMin.y", "1"), (row, "m_Pivot.x", "0"), (row, "m_Pivot.y", "1"));
            parent.AddInstance(BASE, root, (row, "m_AnchorMin.y", "0"), (row, "m_AnchorMax.y", "0"), (row, "m_Pivot.y", "0"));

            using var project = new TempProject().Add("Assets/Row.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab Row", "Row.prefab Row" }, project.Check(ANCHOR));
            Assert.Equal(new[] { "Parent.prefab Row", "Row.prefab Row" }, project.Check(PIVOT));
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 0)]
        [InlineData(4, 0)]
        public void 縦横比を保って親に収める枠は対象外(int mode, int violations)
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Photo", prefab.Add("Root"), "0, 0", "1, 1"), "AspectRatioFitter", $"m_AspectMode: {mode}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(violations, project.Check(ANCHOR).Length);
        }

        [Fact]
        public void 二重に入れ子になったPrefabの値もたどる()
        {
            var source = new PrefabText();
            var button = source.Add("Button");
            var middle = new PrefabText();
            var instance = middle.AddInstance(BASE, middle.Add("Middle"), (button, "m_AnchorMin.x", "0"), (button, "m_AnchorMax.x", "0"));
            var nested = PrefabText.LocalId(instance, button);
            var parent = new PrefabText();
            // 途中で左へ寄せたものを、1 つ目では中央へ戻し、2 つ目では上へも寄せる
            parent.AddInstance(MIDDLE, parent.Add("Root"), (nested, "m_AnchorMin.x", "0.5"), (nested, "m_AnchorMax.x", "0.5"));
            parent.AddInstance(MIDDLE, parent.Add("Root"), (nested, "m_AnchorMin.y", "1"), (nested, "m_AnchorMax.y", "1"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Middle.prefab", middle, MIDDLE).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Middle.prefab Button", "Parent.prefab Button" }, project.Check(ANCHOR));
        }

        [Fact]
        public void 置いた側で外したオブジェクトとその子は数えない()
        {
            var source = new PrefabText();
            var group = source.Add("Group", source.Add("Root"));
            var label = source.Add("Label", group);
            var parent = new PrefabText();
            parent.AddInstance(BASE, parent.Add("Parent"), source.GameObjectOf(group), (label, "m_AnchorMin.x", "0"));

            using var project = new TempProject().Add("Assets/A.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Empty(project.Check(ANCHOR));
        }

        [Fact]
        public void 入れ子のPrefabの中に足したオブジェクトも並べる部品に従う()
        {
            var source = new PrefabText();
            var row = source.Add("Row", source.Add("Root"));
            source.With(row, "HorizontalLayoutGroup");
            var scene = new PrefabText();
            var stripped = scene.AddStripped(BASE, row, scene.AddInstance(BASE, scene.Add("Canvas")));
            scene.Add("Item", stripped, "0, 1", "0, 1");

            using var project = new TempProject().Add("Assets/Row.prefab", source, BASE).Add("Assets/A.unity", scene);
            Assert.Empty(project.Check(ANCHOR));
        }

        [Fact]
        public void 並べる部品の下に置いた入れ子のPrefabは対象外()
        {
            var source = new PrefabText();
            var button = source.Add("Button");
            var parent = new PrefabText();
            var row = parent.Add("Row");
            parent.With(row, "HorizontalLayoutGroup");
            parent.AddInstance(BASE, row, (button, "m_AnchorMin.x", "0"), (button, "m_AnchorMax.x", "0"));

            using var project = new TempProject().Add("Assets/Button.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Empty(project.Check(ANCHOR));
        }
    }
}
