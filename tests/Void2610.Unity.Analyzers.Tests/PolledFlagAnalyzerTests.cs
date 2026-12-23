using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class PolledFlagAnalyzerTests
    {
        [Fact]
        public Task 自分のフラグの見張りを検出()
        {
            return RuleTest.AnalyzeAsync<PolledFlagAnalyzer>(@"
public class Choice
{
    private bool _isWaiting;
    async UniTask Run() => await UniTask.WaitUntil(() => !{|VUA1015:_isWaiting|});
}");
        }

        [Fact]
        public Task ほかの条件は対象外()
        {
            return RuleTest.AnalyzeAsync<PolledFlagAnalyzer>(@"
public class Choice
{
    private int _count;
    async UniTask Run() => await UniTask.WaitUntil(() => _count > 3 && _animator.IsDone);
}");
        }
    }
}
