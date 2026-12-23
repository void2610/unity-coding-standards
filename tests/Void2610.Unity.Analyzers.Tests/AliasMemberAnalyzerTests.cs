using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class AliasMemberAnalyzerTests
    {
        [Fact]
        public Task 呼ぶだけのpublicを検出()
        {
            return RuleTest.AnalyzeAsync<AliasMemberAnalyzer>(@"
public class Tablet
{
    public bool IsVisible { get; private set; }
    public bool {|VUA1011:IsShown|} => IsVisible;
    public void Open(int page) { IsVisible = true; }
    public void {|VUA1011:OpenMenu|}(int page) => Open(page);
}");
        }

        [Fact]
        public Task 引数が変わる呼び出しやprivateは対象外()
        {
            return RuleTest.AnalyzeAsync<AliasMemberAnalyzer>(@"
public class Tablet
{
    public void Open(int page) { }
    public void OpenFirst() => Open(0);
    public void Close() => Hide();
    private void Hide() { }
}");
        }

        [Fact]
        public Task インターフェースの実装は対象外()
        {
            return RuleTest.AnalyzeAsync<AliasMemberAnalyzer>(@"
public interface ICloseable { void Close(); }
public class Tablet : ICloseable
{
    public void Hide() { }
    public void Close() => Hide();
}");
        }
    }
}
