using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class SiblingOrderAnalyzerTests
    {
        [Fact]
        public Task 兄弟の順番を変える呼び出しを検出()
        {
            return RuleTest.AnalyzeAsync<SiblingOrderAnalyzer>(@"
public class HandView
{
    void Raise()
    {
        transform.{|VUA1019:SetSiblingIndex|}(0);
        card.transform.{|VUA1019:SetAsLastSibling|}();
        card?.transform?.{|VUA1019:SetAsFirstSibling|}();
    }
}");
        }

        [Fact]
        public Task 順番を読むだけなら対象外()
        {
            return RuleTest.AnalyzeAsync<SiblingOrderAnalyzer>(@"
public class HandView { int Index() => transform.GetSiblingIndex(); }");
        }

        [Fact]
        public Task デバッグ機能は対象外()
        {
            return RuleTest.AnalyzeAsync<SiblingOrderAnalyzer>(@"
public class Tool { void Raise() => transform.SetAsLastSibling(); }", "/repo/Assets/Scripts/Debug/Sample.cs");
        }
    }
}
