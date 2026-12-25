using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// ボタンの作り方 (VUA6007・VUA6008・VUA6018・VUA6021・VUA6023・VUA6028・VUA6037・VUA6039)
    /// </summary>
    public class ButtonRuleTests
    {
        private const string BASE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string SE = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string TWEEN = "cccccccccccccccccccccccccccccccc";
        private const string OLD_SE = "dddddddddddddddddddddddddddddddd";
        private const string GLOW = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
        private const string MY_BUTTON = "ffffffffffffffffffffffffffffffff";
        private const string VIEW = "22222222222222222222222222222222";
        private const string AUTOMATIC = "m_Navigation:\n    m_Mode: 3";
        private const string MOUSE_ONLY = "m_Navigation:\n    m_Mode: 0";

        private static TempProject CreateProject() => new TempProject()
            .Add("Assets/SelectableSe.cs", "public class SelectableSe : MonoBehaviour, ISelectHandler { }", SE)
            .Add("Assets/SelectableTween.cs", "public class SelectableTween : MonoBehaviour, ISelectHandler { }", TWEEN)
            .Add("Assets/ButtonSe.cs", "public class ButtonSe : MonoBehaviour { }", OLD_SE)
            .Add("Assets/MyButton.cs", "public class MyButton : Button { }", MY_BUTTON)
            .Add("Assets/CardView.cs", "public class CardView : MonoBehaviour { }", VIEW)
            .Add("Assets/Glow.cs", "public class Glow : GlowBase { }", GLOW)
            .Add("Assets/GlowBase.cs", "public abstract class GlowBase : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler { }", "11111111111111111111111111111111");

        [Fact]
        public void 素のButtonを検出し_入れ子の共通ボタンは対象外()
        {
            var source = new PrefabText();
            source.With(source.Add("BaseButton"), "Button");
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(BASE, root);
            parent.With(parent.Add("Raw", root), "Button");
            parent.With(parent.Add("Derived", root), MY_BUTTON);

            using var project = CreateProject().Add("Assets/Button/BaseButton.prefab", source, BASE).Add("Assets/Parent.prefab", parent).Add("Assets/.editorconfig", "[Button/**]\ndotnet_diagnostic.VUA6007.severity = none\n");
            Assert.Equal(new[] { "Parent.prefab Raw", "Parent.prefab Derived" }, project.Check("VUA6007"));
        }

        [Fact]
        public void 画面いっぱいの受け皿と_Viewそのものが押せる部品は対象外()
        {
            var screen = new PrefabText();
            screen.With(screen.Add("Overlay", screen.Add("Root"), size: "1920, 1080"), "Button", MOUSE_ONLY);
            var card = new PrefabText();
            var root = card.Add("CardView");
            card.With(root, "Button", MOUSE_ONLY).With(root, VIEW);

            using var project = CreateProject().Add("Assets/Screen.prefab", screen).Add("Assets/CardView.prefab", card);
            Assert.Empty(project.Check("VUA6007"));
            // カードは押せるので、音と動きは要る
            Assert.Equal(new[] { "CardView.prefab CardView" }, project.Check("VUA6008"));
        }

        [Theory]
        [InlineData(AUTOMATIC, new[] { SE, TWEEN }, true)]
        [InlineData(AUTOMATIC, new[] { SE }, false)]
        [InlineData(AUTOMATIC, new[] { SE, TWEEN, OLD_SE }, false)]
        [InlineData(AUTOMATIC + "\n  m_Transition: 3", new[] { SE }, true)]
        [InlineData(MOUSE_ONLY, new[] { SE, TWEEN }, true)]
        [InlineData(MOUSE_ONLY, new[] { OLD_SE }, false)]
        public void 効果音と演出が付いていなければ検出(string button, string[] scripts, bool isValid)
        {
            var prefab = new PrefabText();
            var target = prefab.Add("Target", prefab.Add("Root"));
            prefab.With(target, "Button", button);
            foreach (var script in scripts) prefab.With(target, script);

            using var project = CreateProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(isValid ? Array.Empty<string>() : new[] { "A.prefab Target" }, project.Check("VUA6008").Distinct());
        }

        [Fact]
        public void 効果音と演出を付ける部品は_プロジェクトの部品の名前に替えられる()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Bare", root), "Button", AUTOMATIC);
            var shared = prefab.Add("Shared", root);
            prefab.With(shared, "Button", AUTOMATIC).With(shared, SE).With(shared, TWEEN);
            var own = prefab.Add("Own", root);
            prefab.With(own, "Button", AUTOMATIC).With(own, GLOW);

            using var project = CreateProject().Add("Assets/A.prefab", prefab).Add("Assets/.editorconfig", "[*.prefab]\ndotnet_code_quality.VUA6008.feedback_components = Glow\n");
            Assert.Equal(new[] { "A.prefab Bare", "A.prefab Shared" }, project.Check("VUA6008"));
        }

        [Fact]
        public void 手で配線した移動先とイベントを検出し_訳を文字へ入れる配線は対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            prefab.With(prefab.Add("Wired", root), "Button", "m_Navigation:\n    m_Mode: 4\n  m_OnClick:\n    m_PersistentCalls:\n      m_Calls:\n      - m_Target: {fileID: 1}\n        m_MethodName: Open");
            prefab.With(prefab.Add("Plain", root), "Button", AUTOMATIC + "\n  m_OnClick:\n    m_PersistentCalls:\n      m_Calls: []");
            prefab.With(prefab.Add("Volume", root), "Slider", "m_OnValueChanged:\n    m_PersistentCalls:\n      m_Calls:\n      - m_Target: {fileID: 1}");
            prefab.With(prefab.Add("Title", root), "LocalizeStringEvent", "m_UpdateString:\n    m_PersistentCalls:\n      m_Calls:\n      - m_Target: {fileID: 1}");

            using var project = CreateProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab Wired" }, project.Check("VUA6018"));
            Assert.Equal(new[] { "A.prefab Wired", "A.prefab Volume" }, project.Check("VUA6023"));
        }

        [Fact]
        public void 選んでも見た目が変わらない部品を検出()
        {
            const string none = "\n  m_Transition: 0";
            const string sameColors = "\n  m_Transition: 1\n  m_Colors:\n    m_NormalColor: {r: 1, g: 1, b: 1, a: 1}\n    m_SelectedColor: {r: 1, g: 1, b: 1, a: 1}";
            const string otherColors = "\n  m_Transition: 1\n  m_Colors:\n    m_NormalColor: {r: 1, g: 1, b: 1, a: 1}\n    m_SelectedColor: {r: 1, g: 1, b: 0, a: 1}";
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            long Add(string name, string properties)
            {
                var rect = prefab.Add(name, root);
                prefab.With(rect, "Button", properties);
                return rect;
            }
            Add("None", AUTOMATIC + none);
            Add("SameColors", AUTOMATIC + sameColors);
            Add("OtherColors", AUTOMATIC + otherColors);
            Add("NotSelectable", "m_Navigation:\n    m_Mode: 0" + none);
            // 音だけでは、選んでいる所が見えない
            prefab.With(Add("SoundOnly", AUTOMATIC + none), SE);
            prefab.With(Add("Glowing", AUTOMATIC + none), GLOW);

            using var project = CreateProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(new[] { "A.prefab None", "A.prefab SameColors", "A.prefab SoundOnly" }, project.Check("VUA6028"));
        }

        [Theory]
        [InlineData("Button")]
        [InlineData(MY_BUTTON)]
        public void 文字だけが違うボタンのVariantを検出(string type)
        {
            var source = new PrefabText();
            var button = source.Add("BaseButton");
            source.With(button, type);
            source.With(source.Add("Label", button), "TextMeshProUGUI", "m_text: 決定", out var text);
            var textOnly = new PrefabText();
            textOnly.AddInstance(BASE, 0, (text, "m_text", "戻る"), (button, "m_AnchoredPosition.x", "10"));
            var resized = new PrefabText();
            resized.AddInstance(BASE, 0, (text, "m_text", "戻る"), (button, "m_SizeDelta.x", "300"));

            using var project = CreateProject().Add("Assets/BaseButton.prefab", source, BASE).Add("Assets/TextOnly.prefab", textOnly).Add("Assets/Resized.prefab", resized);
            Assert.Equal(new[] { "TextOnly.prefab BaseButton" }, project.Check("VUA6021"));
        }

        [Fact]
        public void 当たり判定のある絵が無い部品を検出()
        {
            var source = new PrefabText();
            var button = source.Add("BaseButton");
            source.With(button, "Button", AUTOMATIC).With(button, "Image", "m_RaycastTarget: 1", out var image);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(BASE, root);
            parent.AddInstance(BASE, root, (button, "m_SizeDelta.x", "10"), (image, "m_RaycastTarget", "0"));
            // 絵が子にあってもよい
            var slider = parent.Add("Slider", root);
            parent.With(slider, "Slider", AUTOMATIC).With(parent.Add("Handle", slider), "Image", "m_RaycastTarget: 1");
            parent.With(parent.Add("Dead", root), "Button", AUTOMATIC);

            using var project = CreateProject().Add("Assets/BaseButton.prefab", source, BASE).Add("Assets/Parent.prefab", parent);
            Assert.Equal(new[] { "Parent.prefab BaseButton", "Parent.prefab Dead" }, project.Check("VUA6037"));
        }

        [Theory]
        [InlineData(MOUSE_ONLY, "200, 100", new[] { "Window.prefab CloseButton" })]
        [InlineData(AUTOMATIC, "200, 100", new string[0])]
        [InlineData(MOUSE_ONLY, "1920, 1080", new string[0])]
        public void 最初に選ぶ部品を選ばせない設定にしていれば検出(string navigation, string size, string[] expected)
        {
            var window = new PrefabText();
            var root = window.Add("Window");
            window.With(window.Add("CloseButton", root, size: size), "Button", navigation, out var button).With(root, VIEW, $"defaultFocusElement: {{fileID: {button}}}");

            using var project = CreateProject().Add("Assets/Window.prefab", window);
            Assert.Equal(expected, project.Check("VUA6039"));
        }
    }
}
