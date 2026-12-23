using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class SingleStatementIfAnalyzerTests
    {
        [Fact]
        public Task elseと長い行とコメントとガード節は対象外()
        {
            return RuleTest.AnalyzeAsync<SingleStatementIfAnalyzer>(@"
public class Field
{
    void Run(bool a)
    {
        if (a)
        {
            Plant();
        }
        else Water();

        if (a)
        {
            // 理由
            Plant();
        }

        if (a)
        {
            PlantWithAVeryLongMethodNameThatDoesNotFit(aaaaaaaaaaaaaaaaaaaaaaaaaaaaa, bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb);
        }

        if (a)
        {
            return;
        }
    }
}");
        }

        [Fact]
        public Task 複数行の1文を1行に直す()
        {
            return RuleTest.FixAsync<SingleStatementIfAnalyzer, GuardClauseCodeFixProvider>(@"
public class Field
{
    void Run(bool a)
    {
        {|VUA3007:if|} (a)
        {
            Plant();
        }

        {|VUA3007:if|} (!a)
            Water();
        Finish();
    }
}", @"
public class Field
{
    void Run(bool a)
    {
        if (a) Plant();

        if (!a) Water();
        Finish();
    }
}");
        }
    }
}
