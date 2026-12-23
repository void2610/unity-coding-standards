using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class EnumBranchAnalyzerTests
    {
        [Fact]
        public Task 続く比較を検出()
        {
            return RuleTest.AnalyzeAsync<EnumBranchAnalyzer>(@"
public enum Mode { Plant, Water, Feed }
public class Field
{
    void Run(Mode mode)
    {
        {|VUA3006:if|} (mode == Mode.Plant && !CanPlant()) return;
        if (mode == Mode.Water && !CanWater()) return;
        if (mode == Mode.Feed && !CanFeed()) return;
    }

    void Chain(Mode mode)
    {
        {|VUA3006:if|} (mode == Mode.Plant) Plant();
        else if (mode == Mode.Water) Water();
        else if (mode == Mode.Feed) Feed();
    }
}");
        }

        [Fact]
        public Task 分岐が2つだけや別の値との比較は対象外()
        {
            return RuleTest.AnalyzeAsync<EnumBranchAnalyzer>(@"
public enum Mode { Plant, Water, Feed }
public class Field
{
    void Run(Mode mode, Mode next, int count)
    {
        if (mode == Mode.Plant) return;
        if (mode == Mode.Water) return;
        if (next == Mode.Feed) return;
        if (count == 1) return;
        if (count == 2) return;
        if (count == 3) return;
    }
}");
        }
    }
}
