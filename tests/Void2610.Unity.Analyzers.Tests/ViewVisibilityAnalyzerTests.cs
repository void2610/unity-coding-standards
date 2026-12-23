using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class ViewVisibilityAnalyzerTests
    {
        [Fact]
        public Task View全体の出し消しを検出()
        {
            return RuleTest.AnalyzeAsync<ViewVisibilityAnalyzer>(@"
public class TitleView
{
    private GameObject root;
    public void Show() => root.{|VUA1018:SetActive|}(true);
    public void Hide() { gameObject.{|VUA1018:SetActive|}(false); }
}");
        }

        [Fact]
        public Task 部品の出し分けとView以外は対象外()
        {
            return RuleTest.AnalyzeAsync<ViewVisibilityAnalyzer>(@"
public class TitleView
{
    public void Show(bool hasNotice)
    {
        notice.gameObject.SetActive(hasNotice);
        foreach (var line in _lines) line.SetActive(true);
    }

    public void ShowGuide() => guide.SetActive(true);
}
public class Pool { public void Hide() => _item.SetActive(false); }");
        }
    }
}
