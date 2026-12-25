using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 画像の縦横比 (VUA6006)・色 (VUA6025)・引き伸ばし (VUA6043)
    /// </summary>
    public class ImageRuleTests
    {
        private const string SPRITE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string PREFAB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string WHITE = "m_Color: {r: 1, g: 1, b: 1, a: 1}";

        private static readonly string Simple = $"m_Sprite: {{fileID: 21300000, guid: {SPRITE}, type: 3}}\n  m_Type: 0\n  m_PreserveAspect: 0";

        [Theory]
        [InlineData(200, 100, 0, "m_Type: 0", "m_PreserveAspect: 0", false)]
        [InlineData(100, 100, 0, "m_Type: 0", "m_PreserveAspect: 0", true)]
        [InlineData(100, 100, 0, "m_Type: 3", "m_PreserveAspect: 0", true)]
        [InlineData(100, 100, 0, "m_Type: 0", "m_PreserveAspect: 1", false)]
        [InlineData(100, 100, 8, "m_Type: 1", "m_PreserveAspect: 0", false)]
        [InlineData(100, 100, 0, "m_Type: 1", "m_PreserveAspect: 0", true)]
        public void 枠に引き伸ばした画像の縦横比が違えば検出(int width, int height, int border, string type, string preserveAspect, bool expected)
        {
            // 枠は 100×50
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Icon", prefab.Add("Root")), "Image", $"m_Sprite: {{fileID: 21300000, guid: {SPRITE}, type: 3}}\n  {type}\n  {preserveAspect}");

            using var project = new TempProject().AddImage("Assets/Icon.png", width, height, SPRITE, border).Add("Assets/A.prefab", prefab);
            Assert.Equal(expected ? new[] { "A.prefab Icon" } : Array.Empty<string>(), project.Check("VUA6006"));
        }

        [Fact]
        public void 本体が消えた画像の縦横比は調べない()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Icon", prefab.Add("Root")), "Image", Simple);

            using var project = new TempProject().AddOrphanMeta("Assets/Icon.png", SPRITE).Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check("VUA6006"));
        }

        [Fact]
        public void 縦横で違う倍率も検出し_置いた側で枠を変えれば置いた側で検出()
        {
            var source = new PrefabText();
            var icon = source.Add("Icon", scale: "1, 1, 1");
            source.With(icon, "Image", Simple);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(PREFAB, root);
            parent.AddInstance(PREFAB, root, (icon, "m_SizeDelta.x", "300"));
            parent.With(parent.Add("Flat", root, scale: "1, 0.5, 1"), "Image", Simple);

            using var project = new TempProject().AddImage("Assets/Icon.png", 200, 100, SPRITE).Add("Assets/Icon.prefab", source, PREFAB).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab Flat", "Parent.prefab Icon" }, project.Check("VUA6006").Order());
        }

        [Fact]
        public void 色を重ねた画像を検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            void Add(string name, string sprite, string color) => prefab.With(prefab.Add(name, root), "Image", $"m_Sprite: {{fileID: 21300000, guid: {sprite}, type: 3}}\n  m_Color: {color}");
            Add("Dark", SPRITE, "{r: 0.5, g: 0.5, b: 0.5, a: 1}");
            Add("Faded", SPRITE, "{r: 1, g: 1, b: 1, a: 0.5}");
            Add("Catcher", SPRITE, "{r: 0, g: 0, b: 0, a: 0}");
            Add("BuiltIn", "0000000000000000f000000000000000", "{r: 0, g: 0, b: 0, a: 1}");
            prefab.With(prefab.Add("Plate", root), "Image", "m_Sprite: {fileID: 0}\n  m_Color: {r: 0, g: 0, b: 0, a: 1}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Dark" }, project.Check("VUA6025"));
        }

        [Fact]
        public void 読めない画像は数えない()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Icon", prefab.Add("Root")), "Image", Simple + "\n  " + WHITE);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check("VUA6006"));
        }

        [Theory]
        [InlineData(100, 50, "m_Type: 0", "m_PreserveAspect: 0", false)]
        [InlineData(95, 48, "m_Type: 0", "m_PreserveAspect: 0", false)]
        [InlineData(80, 40, "m_Type: 0", "m_PreserveAspect: 0", true)]
        [InlineData(80, 100, "m_Type: 0", "m_PreserveAspect: 1", false)]
        [InlineData(40, 40, "m_Type: 0", "m_PreserveAspect: 1", true)]
        [InlineData(10, 10, "m_Type: 2", "m_PreserveAspect: 0", false)]
        public void 元の大きさより引き伸ばした画像を検出(int width, int height, string type, string preserveAspect, bool expected)
        {
            // 枠は 100×50
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Icon", prefab.Add("Root")), "Image", $"m_Sprite: {{fileID: 21300000, guid: {SPRITE}, type: 3}}\n  {type}\n  {preserveAspect}");

            using var project = new TempProject().AddImage("Assets/Icon.png", width, height, SPRITE).Add("Assets/A.prefab", prefab);
            Assert.Equal(expected ? new[] { "A.prefab Icon" } : Array.Empty<string>(), project.Check("VUA6043"));
        }
    }
}
