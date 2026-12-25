using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 無くなったもの・使われていないもの・重複しているもの (VUA6034・VUA6035・VUA6036・VUA6045)
    /// </summary>
    public class UnusedAssetRuleTests
    {
        private const string IMAGE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string SHADER = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string DELETED = "cccccccccccccccccccccccccccccccc";
        private const string PREFAB = "dddddddddddddddddddddddddddddddd";
        private const string VIEW = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
        private const string BASE_VIEW = "ffffffffffffffffffffffffffffffff";
        private const string BUILT_IN = "0000000000000000f000000000000000";
        private const string TRIANGLE = "75f5f34dc1b5347e0b8351032682f224";

        [Fact]
        public void 無くなった画像への参照を検出し_組み込みとパッケージの画像は対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            foreach (var (name, guid) in new[] { ("Icon", IMAGE), ("Video", SHADER), ("Deleted", DELETED), ("BuiltIn", BUILT_IN), ("Triangle", TRIANGLE) })
                prefab.With(prefab.Add(name, root), "Image", $"m_Sprite: {{fileID: 21300000, guid: {guid}, type: 3}}");
            prefab.With(prefab.Add("Empty", root), "Image", "m_Sprite: {fileID: 0}");

            // 画像でないファイルを絵に使うこともある
            using var project = new TempProject().AddImage("Assets/Icon.png", 8, 8, IMAGE).Add("Assets/Video.renderTexture", "", SHADER).Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Deleted" }, project.Check("VUA6034"));
        }

        [Fact]
        public void どこからも使われていないPrefabを検出()
        {
            var prefab = new PrefabText();
            prefab.Add("Root");
            string Guid(char digit) => new(digit, 32);
            var scene = new PrefabText();
            scene.AddInstance(Guid('1'), 0);

            using var project = new TempProject().Add("Assets/Main.unity", scene)
                .Add("Assets/Placed.prefab", prefab, Guid('1'))
                .Add("Assets/Grouped.prefab", prefab, Guid('2')).Add("Assets/Group.asset", $"m_SerializeEntries:\n  - m_GUID: {Guid('2')}\n    m_Address: Grouped\n")
                .Add("Assets/Named.prefab", prefab, Guid('3')).Add("Assets/Loader.cs", "class Loader { string _path = \"Prefabs/Named.prefab\"; }", Guid('6'))
                // 説明に名前が出るだけでは、使っていることにならない
                .Add("Assets/Unused.prefab", prefab, Guid('4')).Add("Assets/Chip.cs", "/// <see cref=\"Unused\"/> に落とす\nclass Chip { }", Guid('5'));
            Assert.Equal(new[] { "Unused.prefab Unused" }, project.Check("VUA6035"));
        }

        [Fact]
        public void どこにも付いていないViewを検出し_抽象クラスと継承元は対象外()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("ShopView"), VIEW);
            var scene = new PrefabText();
            scene.AddInstance(PREFAB, 0);

            using var project = new TempProject().Add("Assets/ShopView.prefab", prefab, PREFAB).Add("Assets/Main.unity", scene)
                .Add("Assets/ShopView.cs", "public class ShopView : ListView { }", VIEW)
                .Add("Assets/ListView.cs", "public class ListView : WindowBase { }", BASE_VIEW)
                .Add("Assets/PanelView.cs", "public abstract class PanelView : MonoBehaviour { }", "11111111111111111111111111111111")
                .Add("Assets/VersionView.cs", "public class VersionView : MonoBehaviour { }", "22222222222222222222222222222222")
                .Add("Assets/MapView.cs", "public class MapView { }", "33333333333333333333333333333333");
            Assert.Equal(new[] { "VersionView.cs VersionView" }, project.Check("VUA6035"));
        }

        [Fact]
        public void 置いた所すべてで空のCanBeNullを検出()
        {
            var first = new PrefabText();
            first.With(first.Add("A"), VIEW, "icon: {fileID: 5}\n  badge: {fileID: 0}\n  slots: []\n  frame: {fileID: 0}");
            var second = new PrefabText();
            second.With(second.Add("B"), VIEW, "icon: {fileID: 0}\n  badge: {fileID: 0}\n  slots:\n  - {fileID: 7}\n  frame: {fileID: 0}");

            using var project = new TempProject().Add("Assets/A.prefab", first).Add("Assets/B.prefab", second)
                .Add("Assets/ShopView.cs", "public class ShopView : BaseView { [SerializeField, CanBeNull] private Image icon; [SerializeField, CanBeNull] private Image[] slots; }", VIEW)
                // 使っていない継承元のフィールドは、宣言している側で知らせる
                .Add("Assets/BaseView.cs", "public class BaseView : MonoBehaviour { [SerializeField, CanBeNull] private Image badge; [SerializeField] private Image frame; }", BASE_VIEW);
            Assert.Equal(new[] { "BaseView.cs badge" }, project.Check("VUA6036"));
        }

        [Fact]
        public void 中身の同じ画像を検出()
        {
            using var project = new TempProject()
                .AddImage("Assets/A.png", 8, 8, new string('1', 32)).AddImage("Assets/B.png", 8, 8, new string('2', 32)).AddImage("Assets/C.png", 8, 16, new string('3', 32));
            Assert.Equal(new[] { "B.png B" }, project.Check("VUA6045"));
        }

        [Fact]
        public void スクリプトや画像の違反も_ファイルごとに例外にできる()
        {
            using var project = new TempProject().Add("Assets/.editorconfig", "# キーの名前で読み込む\n[Keys/{left,right}*.png]\ndotnet_diagnostic.VUA6045.severity = none\n")
                .AddImage("Assets/Keys/ctrl.png", 8, 8, new string('1', 32)).AddImage("Assets/Keys/leftctrl.png", 8, 8, new string('2', 32)).AddImage("Assets/Keys/other.png", 8, 8, new string('3', 32));
            Assert.Equal(new[] { "other.png other" }, project.Check("VUA6045"));
            Assert.Empty(project.Check(Linter.UNUSED_SUPPRESSION));
        }
    }
}
