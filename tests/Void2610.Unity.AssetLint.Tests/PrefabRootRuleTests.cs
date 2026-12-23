using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 根の大きさ (VUA6003) と Canvas (VUA6004)
    /// </summary>
    public class PrefabRootRuleTests
    {
        private const string GUID = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        [Theory]
        [InlineData("0, 0, 0")]
        [InlineData("2, 2, 1")]
        public void 等倍でない根を検出(string scale)
        {
            var prefab = new PrefabText();
            prefab.Add("Child", prefab.Add("Root", scale: scale), scale: "2, 2, 2");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/B.unity", prefab);
            Assert.Equal(new[] { "A.prefab Root" }, project.Check("VUA6003"));
        }

        [Fact]
        public void 根の大きさを上書きしたPrefabVariantを検出()
        {
            var source = new PrefabText();
            var root = source.Add("Root");
            var variant = new PrefabText();
            variant.AddInstance(GUID, 0, (root, "m_LocalScale.x", "0"));
            var placed = new PrefabText();
            placed.AddInstance(GUID, placed.Add("Parent"), (root, "m_LocalScale.x", "0.5"));

            using var project = new TempProject().Add("Assets/A.prefab", source, GUID).Add("Assets/Variant.prefab", variant).Add("Assets/Placed.prefab", placed);
            Assert.Equal(new[] { "Variant.prefab Root" }, project.Check("VUA6003"));
        }

        [Fact]
        public void PrefabのCanvasを検出()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Root", scale: "0, 0, 0"), "Canvas");

            // 入れ子にした側では、元の Prefab の Canvas をもう一度は報告しない
            var parent = new PrefabText();
            parent.AddInstance(GUID, parent.Add("Parent"));

            using var project = new TempProject().Add("Assets/A.prefab", prefab, GUID).Add("Assets/B.unity", prefab).Add("Assets/C.prefab", parent);
            Assert.Equal(new[] { "A.prefab Root" }, project.Check("VUA6004"));
        }
    }
}
