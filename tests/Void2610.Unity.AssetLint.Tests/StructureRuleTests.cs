using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 階層の組み方と名前 (VUA6011・VUA6012・VUA6019・VUA6020・VUA6029・VUA6030・VUA6032・VUA6038・VUA6042)
    /// </summary>
    public class StructureRuleTests
    {
        private const string VIEW = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string PART_VIEW = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        [Fact]
        public void 同じ形の兄弟を検出し_子の無いものと標準の部品の中は対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            foreach (var name in new[] { "Yes", "No" }) prefab.With(prefab.Add("Label", prefab.Add(name, root)), "TextMeshProUGUI");
            prefab.Add("IconA", root);
            prefab.Add("IconB", root);
            var slider = prefab.Add("Slider", root);
            prefab.With(slider, "Slider");
            prefab.Add("Fill", prefab.Add("Fill Area", slider));
            prefab.Add("Handle", prefab.Add("Handle Slide Area", slider));

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Yes" }, project.Check("VUA6011"));
        }

        [Fact]
        public void 入れ子のPrefabを並べるだけの入れ物は_同じ形でも対象外()
        {
            const string price = "cccccccccccccccccccccccccccccccc";
            var source = new PrefabText();
            source.With(source.Add("Price"), "TextMeshProUGUI");
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            foreach (var name in new[] { "CardPrices", "ItemPrices" }) prefab.AddInstance(price, prefab.Add(name, root));

            using var project = new TempProject().Add("Assets/Price.prefab", source, price).Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check("VUA6011"));
        }

        [Fact]
        public void 出し入れするViewの根にCanvasGroupが無ければ検出()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("ShopView"), VIEW);
            var grouped = new PrefabText();
            var root = grouped.Add("ShopView");
            grouped.With(root, VIEW).With(root, "CanvasGroup");
            var always = new PrefabText();
            always.With(always.Add("HudView"), PART_VIEW);

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/B.prefab", grouped).Add("Assets/C.prefab", always)
                .Add("Assets/ShopView.cs", "public class ShopView : MonoBehaviour { public void Show() { } }", VIEW)
                .Add("Assets/HudView.cs", "public class HudView : MonoBehaviour { private void Show() { } }", PART_VIEW);
            Assert.Equal(new[] { "A.prefab ShopView" }, project.Check("VUA6012"));
        }

        [Theory]
        [InlineData("public void Show()", 1)]
        [InlineData("public UniTask ShowAsync(CancellationToken ct)", 1)]
        [InlineData("public void Show(bool visible)", 1)]
        [InlineData("public void Hide(float seconds)", 1)]
        [InlineData("public void Show(string title)", 0)]
        [InlineData("public void Show(bool visible, string title)", 0)]
        public void 中身を渡すだけのShowは_出し入れに数えない(string method, int violations)
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("ShopView"), VIEW);

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/ShopView.cs", $"public class ShopView : MonoBehaviour {{ {method} {{ }} }}", VIEW);
            Assert.Equal(violations, project.Check("VUA6012").Length);
        }

        [Theory]
        [InlineData("ShopView.prefab", "違いだけを持つ Prefab Variant にしてください")]
        [InlineData("Other.prefab", "Prefab を 'ShopView' に改名してください")]
        public void 同じ名前のPrefabがもうあれば_Variantにするよう知らせる(string existing, string advice)
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("SmallShop"), VIEW);
            var other = new PrefabText();
            other.Add("Root");

            using var project = new TempProject().Add("Assets/SmallShop.prefab", prefab).Add("Assets/" + existing, other).Add("Assets/ShopView.cs", "public class ShopView : MonoBehaviour { }", VIEW);
            Assert.EndsWith(advice, Assert.Single(project.CheckMessages("VUA6029")));
        }

        [Fact]
        public void 根のViewと名前の違うPrefabと_中の別のViewを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Shop");
            prefab.With(root, VIEW);
            prefab.With(prefab.Add("Price", root), PART_VIEW);

            using var project = new TempProject().Add("Assets/Shop.prefab", prefab).Add("Assets/ShopView.prefab", prefab)
                .Add("Assets/ShopView.cs", "public class ShopView : MonoBehaviour { }", VIEW).Add("Assets/PriceView.cs", "public class PriceView : MonoBehaviour { }", PART_VIEW);
            Assert.Equal(new[] { "Shop.prefab Shop" }, project.Check("VUA6029"));
            Assert.Equal(new[] { "Shop.prefab Price", "ShopView.prefab Price" }, project.Check("VUA6030"));
        }

        [Fact]
        public void Unityが付けた名前と無効な子を検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Image");
            foreach (var name in new[] { "Image", "Text (TMP)", "ItemSlot (2)", "ImageFrame", "Slot2" }) prefab.Add(name, root);
            prefab.Add("Hidden", root, active: false);

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Image", "A.prefab Text (TMP)", "A.prefab ItemSlot (2)" }, project.Check("VUA6019"));
            Assert.Equal(new[] { "A.prefab Hidden" }, project.Check("VUA6032"));
        }

        [Fact]
        public void 無効なPrefabの根は検出し_シーンの根は対象外()
        {
            var file = new PrefabText();
            file.Add("Debug", active: false);

            using var project = new TempProject().Add("Assets/A.prefab", file).Add("Assets/B.unity", file);
            Assert.Equal(new[] { "A.prefab Debug" }, project.Check("VUA6032"));
        }

        [Fact]
        public void 直下のPrefabと_単数形と複数形だけが違うフォルダを検出()
        {
            var prefab = new PrefabText();
            prefab.Add("Root");

            using var project = new TempProject().Add("Assets/Prefabs/Card.prefab", prefab).Add("Assets/Prefabs/Effect/Fire.prefab", prefab).Add("Assets/Prefabs/Effect/Ice.prefab", prefab).Add("Assets/Prefabs/Effects/Wind.prefab", prefab);
            Assert.Equal(new[] { "Card.prefab Card", "Fire.prefab Fire" }, project.Check("VUA6020"));
        }

        [Fact]
        public void 同じ名前の兄弟を検出()
        {
            const string label = "cccccccccccccccccccccccccccccccc";
            var source = new PrefabText();
            source.Add("Label");
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.Add("Chip", root);
            prefab.Add("Chip", root);
            // 親が違えば、道筋で見分けられる
            prefab.Add("Chip", prefab.Add("Group", root));
            prefab.AddInstance(label, root);
            prefab.AddInstance(label, root);

            using var project = new TempProject().Add("Assets/Label.prefab", source, label).Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Chip" }, project.Check("VUA6038"));
        }

        [Fact]
        public void 別々のPrefabにある同じ形を_親の側で1回だけ検出()
        {
            const string icon = "cccccccccccccccccccccccccccccccc";
            const string other = "dddddddddddddddddddddddddddddddd";
            PrefabText Create(string name, string sprite)
            {
                var prefab = new PrefabText();
                var root = prefab.Add(name);
                prefab.With(root, "Image");
                var bar = prefab.Add("Bar", root);
                var fill = prefab.Add("Fill", bar);
                prefab.With(fill, "Image", $"m_Sprite: {{fileID: 21300000, guid: {sprite}, type: 3}}").With(prefab.Add("Edge", fill), "Image");
                return prefab;
            }

            using var project = new TempProject().Add("Assets/A.prefab", Create("A", icon)).Add("Assets/B.prefab", Create("B", icon)).Add("Assets/C.prefab", Create("C", other));
            Assert.Equal(new[] { "A.prefab A" }, project.Check("VUA6042"));
        }

        [Theory]
        [InlineData("", 0)]
        [InlineData("m_Sprite: {fileID: 21300000, guid: cccccccccccccccccccccccccccccccc, type: 3}", 1)]
        public void 絵の無い箱に文字を載せただけの組は_同じ形でも対象外(string sprite, int violations)
        {
            // 根まで同じ形にならないように、ほかの子の数を変える
            PrefabText Create(string name, int others)
            {
                var prefab = new PrefabText();
                var root = prefab.Add(name);
                var plate = prefab.Add("Plate", root);
                prefab.With(plate, "Image", sprite).With(prefab.Add("Label", plate), "Text");
                for (var i = 0; i < others; i++) prefab.Add($"Other{i}", root);
                return prefab;
            }

            using var project = new TempProject().Add("Assets/A.prefab", Create("A", 1)).Add("Assets/B.prefab", Create("B", 2));
            Assert.Equal(violations, project.Check("VUA6042").Length);
        }
    }
}
