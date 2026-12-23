using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class UnityObjectNullComparisonAnalyzerTests
    {
        [Fact]
        public Task 値が要る所とUnity以外は対象外()
        {
            return RuleTest.AnalyzeAsync<UnityObjectNullComparisonAnalyzer>(@"
public class Service { }
public class Shop
{
    private Sprite _icon;
    private Service _service;
    bool HasIcon => _icon != null;
    void Run()
    {
        var has = _icon != null;
        if (_service != null) return;
    }
}");
        }

        [Fact]
        public Task 条件の比較を直す()
        {
            return RuleTest.FixAsync<UnityObjectNullComparisonAnalyzer, UnityObjectNullComparisonCodeFixProvider>(@"
public class CardData : ScriptableObject { }
public class Shop
{
    private Sprite _icon;
    private CardData[] _cards;
    void Run()
    {
        if ({|VUA3008:_icon == null|}) return;
        if ({|VUA3008:_cards[0] != null|} && _ready) Open();
        var color = {|VUA3008:null == _icon|} ? 0 : 1;
    }
}", @"
public class CardData : ScriptableObject { }
public class Shop
{
    private Sprite _icon;
    private CardData[] _cards;
    void Run()
    {
        if (!_icon) return;
        if (_cards[0] && _ready) Open();
        var color = !_icon ? 0 : 1;
    }
}");
        }
    }
}
