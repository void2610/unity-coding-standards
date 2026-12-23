using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class SetSelectedGameObjectAnalyzerTests
    {
        [Fact]
        public Task 直接呼ぶと検出()
        {
            return RuleTest.AnalyzeAsync<SetSelectedGameObjectAnalyzer>(@"
public class ShopView { void Select() => EventSystem.current.{|VUA1007:SetSelectedGameObject|}(button.gameObject); }");
        }

        [Fact]
        public Task エディタ拡張は対象外()
        {
            return RuleTest.AnalyzeAsync<SetSelectedGameObjectAnalyzer>(@"
public class Tool { void Select() => EventSystem.current.SetSelectedGameObject(button.gameObject); }", "/repo/Assets/Scripts/Editor/Sample.cs");
        }
    }
}
