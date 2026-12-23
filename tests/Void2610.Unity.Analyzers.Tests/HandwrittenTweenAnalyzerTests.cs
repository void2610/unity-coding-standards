using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class HandwrittenTweenAnalyzerTests
    {
        [Fact]
        public Task 手書きの補間を検出()
        {
            return RuleTest.AnalyzeAsync<HandwrittenTweenAnalyzer>(@"
public class Fade
{
    async UniTask Run()
    {
        var elapsed = 0f;
        {|VUA1012:while|} (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            _group.alpha = Mathf.Lerp(0f, 1f, elapsed);
            await UniTask.Yield();
        }
    }
}");
        }

        [Fact]
        public Task 追従と待つだけのループは対象外()
        {
            return RuleTest.AnalyzeAsync<HandwrittenTweenAnalyzer>(@"
public class Follow
{
    async UniTask Run()
    {
        while (_active) { _position = Vector3.SmoothDamp(_position, _target, ref _velocity, 0.1f); await UniTask.Yield(); }
        while (_elapsed < 1f) { _elapsed += Time.deltaTime; await UniTask.Yield(); }
    }
}");
        }
    }
}
