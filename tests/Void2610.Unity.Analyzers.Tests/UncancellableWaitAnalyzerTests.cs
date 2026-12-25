using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class UncancellableWaitAnalyzerTests
    {
        [Fact]
        public Task トークンの無い待ちを検出()
        {
            return RuleTest.AnalyzeAsync<UncancellableWaitAnalyzer>(@"
public class TitleView
{
    public async UniTask PlayAsync()
    {
        await UniTask.{|VUA1025:Delay|}(200);
        await UniTask.{|VUA1025:Yield|}();
        await UniTask.{|VUA1025:WaitUntil|}(() => _isReady);
        await canvasGroup.FadeIn(0.2f).{|VUA1025:ToUniTask|}();
    }
}");
        }

        [Fact]
        public Task トークンを渡していれば対象外()
        {
            return RuleTest.AnalyzeAsync<UncancellableWaitAnalyzer>(@"
using System.Threading;
public class TitleView
{
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    public async UniTask PlayAsync(CancellationToken cancellation)
    {
        var ct = this.GetCancellationTokenOnDestroy();
        await UniTask.Delay(200, cancellationToken: cancellation);
        await UniTask.Yield(PlayerLoopTiming.Update, _lifetime.Token);
        await UniTask.NextFrame(destroyCancellationToken);
        await UniTask.DelayFrame(3, cancellationToken: this.GetCancellationTokenOnDestroy());
        await canvasGroup.FadeIn(0.2f).ToUniTask(ct);
        await UniTask.WhenAll(_tasks);
        await _timer.Delay(200);
    }
}");
        }

        [Fact]
        public Task テストは対象外()
        {
            return RuleTest.AnalyzeAsync<UncancellableWaitAnalyzer>("public class A { public async UniTask Run() => await UniTask.Yield(); }", "/repo/Assets/Tests/EditMode/ATest.cs");
        }
    }
}
