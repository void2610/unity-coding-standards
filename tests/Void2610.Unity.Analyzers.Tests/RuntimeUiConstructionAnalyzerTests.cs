using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class RuntimeUiConstructionAnalyzerTests
    {
        [Fact]
        public Task UIの部品を付けると検出()
        {
            return RuleTest.AnalyzeAsync<RuntimeUiConstructionAnalyzer>(@"
public class PvService
{
    void Build(GameObject root)
    {
        root.{|VUA1008:AddComponent<Canvas>|}();
        root.AddComponent({|VUA1008:typeof(CanvasGroup)|});
        var image = new GameObject(""Image"", {|VUA1008:typeof(RectTransform)|});
    }
}");
        }

        [Fact]
        public Task UIではない部品は対象外()
        {
            return RuleTest.AnalyzeAsync<RuntimeUiConstructionAnalyzer>(@"
public class Pool { void Build(GameObject root) { root.AddComponent<AudioSource>(); var empty = new GameObject(""Empty""); } }");
        }

        [Fact]
        public Task デバッグ機能は対象外()
        {
            return RuleTest.AnalyzeAsync<RuntimeUiConstructionAnalyzer>(@"
public class Overlay { void Build(GameObject root) => root.AddComponent<Canvas>(); }", "/repo/Assets/Scripts/Debug/Overlay.cs");
        }
    }
}
