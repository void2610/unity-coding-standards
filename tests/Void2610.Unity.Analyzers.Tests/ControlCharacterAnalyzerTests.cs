using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class ControlCharacterAnalyzerTests
    {
        [Fact]
        public Task 改行とタブとエスケープは対象外()
        {
            return RuleTest.AnalyzeAsync<ControlCharacterAnalyzer>(@"
public class Key {	public string Join(string a, string b) => a + ""\0"" + b; }");
        }

        [Fact]
        public Task 生のNULを検出()
        {
            return RuleTest.AnalyzeAsync<ControlCharacterAnalyzer>("public class Key { string Separator = \"{|VUA3009:\0|}\"; }");
        }
    }
}
