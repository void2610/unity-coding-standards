using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class SelfTypedConfigAnalyzerTests
    {
        [Fact]
        public Task 自分と同じ型の設定を検出()
        {
            return RuleTest.AnalyzeAsync<SelfTypedConfigAnalyzer>(@"
public class MapConfig : ScriptableObject
{
    [SerializeField] private MapConfig {|VUA1016:exhibitConfig|};
    public MapConfig {|VUA1016:next|};
}");
        }

        [Fact]
        public Task 別の型とシリアライズしない参照は対象外()
        {
            return RuleTest.AnalyzeAsync<SelfTypedConfigAnalyzer>(@"
public class MapConfig : ScriptableObject { [SerializeField] private OtherConfig other; private MapConfig _cache; }
public class Node { public Node next; }");
        }
    }
}
