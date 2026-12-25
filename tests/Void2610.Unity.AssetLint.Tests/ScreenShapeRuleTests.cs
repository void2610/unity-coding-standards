using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 画面の形が変わったときの崩れ (VUA6046)
    /// </summary>
    public class ScreenShapeRuleTests
    {
        private const string RULE = "VUA6046";
        private const string GUID = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string TALL = "1920x1920";
        private const string NARROW = "1440x1080";

        private static TempProject CreateProject(string sizes) => new TempProject().Add("Assets/.editorconfig", $"[*.{{prefab,unity}}]\ndotnet_code_quality.{RULE}.canvas_sizes = {sizes}\n");

        // 画面いっぱいの根。上に一覧を伸ばし、下の余白に検索欄を置く。基準の 1920x1080 ではどちらの付け方でも同じ見た目になる
        private static long AddList(PrefabText prefab, long parent, bool toEdge)
        {
            var root = prefab.Add("List", parent, "0, 0", "1, 1", size: "0, 0");
            prefab.Add("Grid", root, "0, 0", "1, 1", position: "0, 50", size: "-100, -200");
            if (toEdge) prefab.Add("Search", root, "0.5, 0", "0.5, 0", position: "0, 70", size: "300, 60");
            else prefab.Add("Search", root, position: "0, -470", size: "300, 60");
            return root;
        }

        [Theory]
        [InlineData(false, new[] { "A.prefab Search" })]
        [InlineData(true, new string[0])]
        public void 端に置くものを中央に付けていて_画面の形を変えると重なれば検出(bool toEdge, string[] expected)
        {
            var prefab = new PrefabText();
            AddList(prefab, 0, toEdge);

            using var project = CreateProject($"2700x1080, {TALL}").Add("Assets/A.prefab", prefab);
            Assert.Equal(expected, project.Check(RULE));
        }

        [Fact]
        public void どの形の画面で何と重なるかを知らせる()
        {
            var prefab = new PrefabText();
            AddList(prefab, 0, false);

            using var project = CreateProject($"2700x1080, {TALL}").Add("Assets/A.prefab", prefab);
            Assert.StartsWith("'Search' は、画面が 1920x1920 のときに 'Grid' と重なります。", Assert.Single(project.CheckMessages(RULE)));
        }

        [Fact]
        public void 親からはみ出すものと潰れるものを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root", min: "0, 0", max: "1, 1", size: "0, 0");
            prefab.Add("Wide", root, position: "0, 400", size: "1800, 100");
            prefab.Add("Thin", root, "0, 0", "1, 0", position: "0, 100", size: "-1500, 100");
            prefab.Add("Fitted", root, "0, 0.5", "1, 0.5", size: "-120, 100");

            using var project = CreateProject(NARROW).Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Wide", "A.prefab Thin" }, project.Check(RULE));
        }

        [Fact]
        public void 基準の形でも重ねて置いてあるものは対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root", min: "0, 0", max: "1, 1", size: "0, 0");
            prefab.Add("Back", root, "0, 0", "1, 1", size: "0, 0");
            prefab.Add("Badge", root);

            using var project = CreateProject(TALL).Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check(RULE));
        }

        [Fact]
        public void シーンのCanvasの下でも見て_入れ子のPrefabの中は元の側だけで知らせる()
        {
            var source = new PrefabText();
            AddList(source, 0, false);
            var scene = new PrefabText();
            // Canvas の大きさは Unity が決めるので、ファイルには 0 と書かれている
            var canvas = scene.Add("Canvas", min: "0, 0", max: "0, 0", size: "0, 0");
            scene.With(canvas, "Canvas", "m_RenderMode: 0");
            scene.AddInstance(GUID, canvas);
            AddList(scene, canvas, false);

            using var project = CreateProject(TALL).Add("Assets/List.prefab", source, GUID).Add("Assets/Main.unity", scene);
            Assert.Equal(new[] { "List.prefab Search", "Main.unity Search" }, project.Check(RULE));
        }

        [Fact]
        public void 大きさを決めていないプロジェクトでは見ず_読めない大きさは知らせる()
        {
            var prefab = new PrefabText();
            AddList(prefab, 0, false);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check(RULE));
            using var broken = CreateProject("16:10").Add("Assets/A.prefab", prefab);
            Assert.Contains("16:10", Assert.Throws<FormatException>(() => broken.Check(RULE)).Message);
        }
    }
}
