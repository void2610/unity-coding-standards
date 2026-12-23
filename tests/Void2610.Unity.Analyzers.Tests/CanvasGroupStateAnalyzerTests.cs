using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class CanvasGroupStateAnalyzerTests
    {
        [Fact]
        public Task 一部だけや混ざった値は対象外()
        {
            return RuleTest.AnalyzeAsync<CanvasGroupStateAnalyzer>(@"
public class Panel
{
    void Set(bool visible)
    {
        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = true;
        _other.interactable = visible;
        _other.blocksRaycasts = visible;
    }
}");
        }

        [Fact]
        public Task 全部隠す3行をHideに直す()
        {
            return RuleTest.FixAsync<CanvasGroupStateAnalyzer, CanvasGroupStateCodeFixProvider>(@"
using Void2610.UnityTemplate;

public class Panel
{
    void Close()
    {
        Prepare();
        {|VUA1010:_group.alpha = 0f;|}
        _group.interactable = false;
        _group.blocksRaycasts = false;
        Finish();
    }
}", @"
using Void2610.UnityTemplate;

public class Panel
{
    void Close()
    {
        Prepare();
        _group.Hide();
        Finish();
    }
}");
        }

        [Fact]
        public Task 順番が違ってもShowに直しusingを足す()
        {
            return RuleTest.FixAsync<CanvasGroupStateAnalyzer, CanvasGroupStateCodeFixProvider>(@"
using UnityEngine;

public class Panel
{
    void Open()
    {
        {|VUA1010:_group.interactable = true;|}
        _group.blocksRaycasts = true;
        _group.alpha = 1;
    }
}", @"
using UnityEngine;
using Void2610.UnityTemplate;

public class Panel
{
    void Open()
    {
        _group.Show();
    }
}");
        }
    }
}
