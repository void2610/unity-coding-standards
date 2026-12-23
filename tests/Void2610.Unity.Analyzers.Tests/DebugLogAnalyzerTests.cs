using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class DebugLogAnalyzerTests
    {
        [Fact]
        public Task DebugLogを検出()
        {
            return RuleTest.AnalyzeAsync<DebugLogAnalyzer>(@"
using UnityEngine;

public class Service
{
    void Run()
    {
        {|VUA1009:Debug.Log|}(""a"");
        {|VUA1009:UnityEngine.Debug.LogWarning|}(""b"");
    }
}");
        }

        [Fact]
        public Task 自作のDebugとロガーは対象外()
        {
            return RuleTest.AnalyzeAsync<DebugLogAnalyzer>(@"
namespace Game
{
    public static class Debug { public static void Log(string text) { } }
    public class Service { void Run() { Debug.Log(""a""); _logger.LogWarning(""b""); } }
}");
        }

        [Fact]
        public Task エディタ拡張は対象外()
        {
            return RuleTest.AnalyzeAsync<DebugLogAnalyzer>(@"
public class Tool { void Run() => Debug.Log(""a""); }", "/repo/Assets/Scripts/Editor/Sample.cs");
        }
    }
}
