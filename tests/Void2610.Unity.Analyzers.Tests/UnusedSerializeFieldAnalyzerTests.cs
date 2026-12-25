using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class UnusedSerializeFieldAnalyzerTests
    {
        [Fact]
        public Task コードに出てこないフィールドを検出()
        {
            return RuleTest.AnalyzeAsync<UnusedSerializeFieldAnalyzer>(@"
public partial class ShopView : MonoBehaviour
{
    [SerializeField] private Text titleText;
    [SerializeField] private Text {|VUA1020:forgottenText|};
    [SerializeField, ShowIf(nameof(hasIcon))] private Image icon;
    [SerializeField] private bool hasIcon;
    [SerializeField] private Image frame;
    private int _unused;
    public void Show() => titleText.text = icon.name;
}
public partial class ShopView
{
    private void Hide() => frame.enabled = false;
}");
        }

        [Fact]
        public Task 公開しているフィールドは_ほかの型で使っていてもよい()
        {
            return RuleTest.AnalyzeAsync<UnusedSerializeFieldAnalyzer>(@"
public class HealAction
{
    [SerializeField] public int amount;
    [SerializeField] public int {|VUA1020:turns|};
}
public class Player { public void Heal(HealAction action) => Hp += action.amount; }");
        }
    }
}
