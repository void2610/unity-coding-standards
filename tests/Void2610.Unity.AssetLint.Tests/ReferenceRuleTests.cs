using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// 参照の配線 (VUA6009・VUA6010) と、数の決まった並び (VUA6031)
    /// </summary>
    public class ReferenceRuleTests
    {
        private const string VIEW = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string BASE_VIEW = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string DERIVED_TEXT = "cccccccccccccccccccccccccccccccc";

        [Fact]
        public void 空の参照を継承元のフィールドまで検出()
        {
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Root"), VIEW, "title: {fileID: 0}\n  icon: {fileID: 0}\n  closeButton: {fileID: 0}\n  slots:\n  - {fileID: 5}\n  - {fileID: 0}\n  removed: {fileID: 0}\n  label: {fileID: 7}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab)
                .Add("Assets/ShopView.cs", """
                    public class ShopView : WindowBase
                    {
                        [SerializeField] private Text title;
                        [SerializeField, CanBeNull] private Image icon;
                        [SerializeField] private Image[] slots;
                        [SerializeField] private Text label;
                    }
                    """, VIEW)
                .Add("Assets/WindowBase.cs", "public abstract class WindowBase : MonoBehaviour { [SerializeField] private Button closeButton; }", BASE_VIEW);
            // 名前はオブジェクトの名前なので、フィールドの数だけ並ぶ。C# に無い removed は数えない
            Assert.Equal(new[] { "A.prefab Root", "A.prefab Root", "A.prefab Root" }, project.Check("VUA6009"));
        }

        [Theory]
        [InlineData(true, new string[0])]
        [InlineData(false, new[] { "Highlighter.prefab Root" })]
        public void 置いた所すべてで入れている参照は対象外(bool isWired, string[] expected)
        {
            const string highlighter = "dddddddddddddddddddddddddddddddd";
            const string map = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
            var prefab = new PrefabText();
            prefab.With(prefab.Add("Root"), VIEW, "grid: {fileID: 0}", out var component);
            // 別の Prefab に入れ子にしただけの所は、その先で入れているかを見る
            var parent = new PrefabText();
            var instance = parent.AddInstance(highlighter, parent.Add("Map"));
            var scene = new PrefabText();
            scene.AddInstance(map, 0, (PrefabText.LocalId(instance, component), "grid.fileID", "7"));
            scene.AddInstance(highlighter, 0, isWired ? new[] { (component, "grid.fileID", "7") } : Array.Empty<(long, string, string)>());

            using var project = new TempProject().Add("Assets/Highlighter.prefab", prefab, highlighter).Add("Assets/Map.prefab", parent, map).Add("Assets/Main.unity", scene)
                .Add("Assets/Highlighter.cs", "public class Highlighter : MonoBehaviour { [SerializeField] private Grid grid; }", VIEW);
            Assert.Equal(expected, project.Check("VUA6009"));
        }

        [Fact]
        public void 同じPrefabの中の見本を複製していれば検出()
        {
            const string row = "cccccccccccccccccccccccccccccccc";
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            var template = prefab.Add("RowTemplate", root);
            prefab.With(root, VIEW, $"rowTemplate: {{fileID: {template}}}\n  cellPrefab: {{fileID: 1, guid: {row}, type: 3}}\n  container: {{fileID: {root}}}");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/ListView.cs", """
                public class ListView : MonoBehaviour
                {
                    [SerializeField] private GameObject rowTemplate;
                    [SerializeField] private GameObject cellPrefab;
                    [SerializeField] private Transform container;
                    private void Build()
                    {
                        Instantiate(rowTemplate, container);
                        Object.Instantiate(cellPrefab, container);
                    }
                }
                """, VIEW);
            Assert.Equal(new[] { "A.prefab Root" }, project.Check("VUA6010"));
        }

        [Fact]
        public void 数の決まった並びのLayoutGroupを検出()
        {
            var prefab = new PrefabText();
            var root = prefab.Add("Root");
            long AddRow(string name, string layout = "m_ChildControlWidth: 0")
            {
                var row = prefab.Add(name, root);
                prefab.With(row, "HorizontalLayoutGroup", layout);
                return row;
            }
            prefab.Add("Icon", AddRow("Fixed"));
            AddRow("Empty");
            var filled = AddRow("Filled");
            prefab.Add("Sample", filled);
            var skip = prefab.Add("Skip", AddRow("Repacked"));
            prefab.With(root, VIEW, $"container: {{fileID: {filled}}}\n  skipButton: {{fileID: {skip}}}");
            prefab.With(prefab.Add("Label", AddRow("Text", "m_ChildControlWidth: 1")), "TextMeshProUGUI");
            prefab.With(prefab.Add("Label", AddRow("LegacyText", "m_ChildControlWidth: 1")), "Text");
            prefab.With(prefab.Add("Label", AddRow("DerivedText", "m_ChildControlWidth: 1")), DERIVED_TEXT);
            var sized = prefab.Add("Label", AddRow("SizedText", "m_ChildControlWidth: 1"));
            prefab.With(sized, "TextMeshProUGUI").With(sized, "LayoutElement", "m_PreferredWidth: 100");

            using var project = new TempProject().Add("Assets/A.prefab", prefab).Add("Assets/PassageText.cs", "public class PassageText : Text { }", DERIVED_TEXT).Add("Assets/ListView.cs", """
                public class ListView : MonoBehaviour
                {
                    [SerializeField] private GameObject cellPrefab;
                    [SerializeField] private Transform container;
                    [SerializeField] private RectTransform skipButton;
                    private void Build() => Instantiate(cellPrefab, container);
                    private void Refresh(bool canSkip) => skipButton.gameObject.SetActive(canSkip);
                }
                """, VIEW);
            Assert.Equal(new[] { "A.prefab Fixed", "A.prefab SizedText" }, project.Check("VUA6031"));
        }
    }
}
