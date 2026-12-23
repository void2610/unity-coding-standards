using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class FormerlySerializedAsAnalyzerTests
    {
        [Fact]
        public Task 属性を検出()
        {
            return RuleTest.AnalyzeAsync<FormerlySerializedAsAnalyzer>(@"
public class Page { [{|VUA1013:FormerlySerializedAs(""old"")|}] [SerializeField] private int value; }");
        }
    }
}
