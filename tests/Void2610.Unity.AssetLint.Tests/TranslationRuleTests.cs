using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 画面に出る日本語の訳 (VUA6033)
    /// </summary>
    public class TranslationRuleTests
    {
        private const string TABLE = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string VIEW = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string LABEL = "cccccccccccccccccccccccccccccccc";

        private static TempProject CreateProject() => new TempProject().Add("Assets/UI Shared Data.asset", $"MonoBehaviour:\n  m_TableCollectionName: UI\n  m_TableCollectionNameGuidString: {TABLE}\n  m_Entries:\n  - m_Id: 123\n    m_Key: UI_SLEEP\n    m_Metadata:\n      m_Items: []\n");

        private static string KeyOf(string id, string table = "GUID:" + TABLE, string key = "") => $"m_StringReference:\n    m_TableReference:\n      m_TableCollectionName: {table}\n    m_TableEntryReference:\n      m_KeyId: {id}\n      m_Key: {key}";

        [Theory]
        [InlineData("眠る", "123", new string[0])]
        [InlineData("眠る", "0", new[] { "A.prefab Label" })]
        [InlineData("Sleep", "0", new string[0])]
        [InlineData("眠る", "999", new[] { "A.prefab Label", "A.prefab Label" })]
        public void 訳のキーが無い日本語と_表に無いキーを検出(string text, string keyId, string[] expected)
        {
            var prefab = new PrefabText();
            var label = prefab.Add("Label", prefab.Add("Root"));
            prefab.With(label, "TextMeshProUGUI", $"m_text: {text}").With(label, "LocalizeStringEvent", KeyOf(keyId));

            using var project = CreateProject().Add("Assets/A.prefab", prefab);
            Assert.Equal(expected, project.Check("VUA6033"));
        }

        [Fact]
        public void キーは名前でも引ける()
        {
            var prefab = new PrefabText();
            var label = prefab.Add("Label", prefab.Add("Root"));
            prefab.With(label, "TextMeshProUGUI", "m_text: 眠る").With(label, "LocalizeStringEvent", KeyOf("0", "UI", "UI_SLEEP"));

            using var project = CreateProject().Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check("VUA6033"));
        }

        [Theory]
        [InlineData("UI_SLEEP", new string[0])]
        [InlineData("UI_SLEPT", new[] { "A.prefab Label" })]
        [InlineData("", new[] { "A.prefab Label" })]
        public void 表のキーを名前で持つ自作の部品も_訳とみなす(string key, string[] expected)
        {
            var prefab = new PrefabText();
            var label = prefab.Add("Label", prefab.Add("Root"));
            prefab.With(label, "Text", "m_Text: 眠る").With(label, VIEW, $"key: {key}");

            using var project = CreateProject().Add("Assets/A.prefab", prefab).Add("Assets/FixedLabel.cs", "public class FixedLabel : MonoBehaviour { [SerializeField] private string key; }", VIEW);
            Assert.Equal(expected, project.Check("VUA6033"));
        }

        [Fact]
        public void 訳の部品が無ければ検出し_Csharpが使っているフィールドの指す文字は対象外()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            var texts = new Dictionary<string, long>();
            foreach (var name in new[] { "Title", "Body", "Forgotten" })
            {
                prefab.With(prefab.Add(name, root), "TextMeshProUGUI", "m_text: 日本語", out var id);
                texts[name] = id;
            }
            prefab.With(root, VIEW, $"titleText: {{fileID: {texts["Title"]}}}\n  forgottenText: {{fileID: {texts["Forgotten"]}}}");

            using var project = CreateProject().Add("Assets/A.prefab", prefab)
                .Add("Assets/ShopView.cs", "public class ShopView : MonoBehaviour { [SerializeField] private TMP_Text titleText; [SerializeField] private TMP_Text forgottenText; private void Start() => titleText.text = \"\"; }", VIEW);
            Assert.Equal(new[] { "A.prefab Body", "A.prefab Forgotten" }, project.Check("VUA6033"));
        }

        [Fact]
        public void 共通の文字のPrefabは_文を入れた側で見る()
        {
            var label = new PrefabText();
            var rect = label.Add("Label");
            label.With(rect, "TextMeshProUGUI", "m_text: Label", out var text).With(rect, "LocalizeStringEvent", KeyOf("0", ""), out var localize);
            var parent = new PrefabText();
            var root = parent.Add("Root");
            parent.AddInstance(LABEL, root, (rect, "m_AnchoredPosition.x", "10"), (text, "m_text", "眠る"), (localize, "m_StringReference.m_TableReference.m_TableCollectionName", "GUID:" + TABLE), (localize, "m_StringReference.m_TableEntryReference.m_KeyId", "123"));
            parent.AddInstance(LABEL, root, (text, "m_text", "進む"));

            using var project = CreateProject().Add("Assets/Label.prefab", label, LABEL).Add("Assets/A.prefab", parent);
            Assert.Equal(new[] { "A.prefab Label" }, project.Check("VUA6033"));
        }

        [Fact]
        public void 訳の表を持たないゲームでは見ない()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Label"), "TextMeshProUGUI", "m_text: 眠る");

            using var project = new TempProject().Add("Assets/A.prefab", prefab);
            Assert.Empty(project.Check("VUA6033"));
        }
    }
}
