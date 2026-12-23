using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 根の大きさ (VUA6003) と Canvas (VUA6004)
    /// </summary>
    public class PrefabRootRuleTests
    {
        [Theory]
        [InlineData("0, 0, 0")]
        [InlineData("2, 2, 1")]
        public void 等倍でない根を検出(string scale)
        {
            var prefab = new PrefabText();
            prefab.Add("Child", prefab.Add("Root", scale: scale), scale: "2, 2, 2");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/B.unity", prefab);
            Assert.Equal(new[] { "A.prefab VUA6003 Root" }, project.Check());
        }

        [Fact]
        public void 根の大きさを上書きしたPrefabVariantを検出()
        {
            const string guid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            var source = new PrefabText();
            var root = source.Add("Root");
            var variant = new PrefabText();
            variant.AddInstance(guid, 0, (root, "m_LocalScale.x", "0"));
            var placed = new PrefabText();
            placed.AddInstance(guid, placed.Add("Parent"), (root, "m_LocalScale.x", "0.5"));

            using var project = new TempProject().Add("Assets/A.prefab", source, guid).Add("Assets/Variant.prefab", variant).Add("Assets/Placed.prefab", placed);
            Assert.Equal(new[] { "Variant.prefab VUA6003 Root" }, project.Check());
        }

        [Fact]
        public void PrefabのCanvasを検出()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Root", scale: "0, 0, 0"), "Canvas");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/B.unity", prefab);
            Assert.Equal(new[] { "A.prefab VUA6004 Root" }, project.Check());
        }
    }
}
