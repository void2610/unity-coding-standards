using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class TimedWaitInTestAnalyzerTests
    {
        [Fact]
        public Task テストの秒数待ちを検出()
        {
            return RuleTest.AnalyzeAsync<TimedWaitInTestAnalyzer>(@"
public class BattleScenarios
{
    IEnumerable Run()
    {
        yield return {|VUA5001:ScenarioStep.WaitSeconds|}(0.5f);
        yield return {|VUA5001:new WaitForSeconds(1f)|};
        {|VUA5001:UniTask.Delay|}(100);
        yield return ScenarioStep.WaitFrames(3);
    }
}", "/repo/Assets/Tests/PlayMode/BattleScenarios.cs");
        }

        [Fact]
        public Task 製品のコードは対象外()
        {
            return RuleTest.AnalyzeAsync<TimedWaitInTestAnalyzer>(@"
public class Fade { async UniTask Run() => await UniTask.Delay(100); }");
        }
    }
}
