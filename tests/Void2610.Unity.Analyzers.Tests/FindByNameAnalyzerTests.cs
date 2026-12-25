using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class FindByNameAnalyzerTests
    {
        [Fact]
        public Task 名前で探していれば検出()
        {
            return RuleTest.AnalyzeAsync<FindByNameAnalyzer>(@"
public class ShopView
{
    private const string ICON = ""Icon"";
    private Transform Root { get; }
    public void Show(int index)
    {
        var icon = transform.{|VUA1022:Find|}(ICON);
        var slot = button.transform.{|VUA1022:Find|}($""Slot{index}"");
        var canvas = GameObject.{|VUA1022:Find|}(""Canvas"");
        var player = GameObject.{|VUA1022:FindWithTag|}(""Player"");
        var child = Root.{|VUA1022:Find|}(""Child"");
    }
}");
        }

        [Fact]
        public Task 種類で探したものを名前で選んでいれば検出()
        {
            return RuleTest.AnalyzeAsync<FindByNameAnalyzer>(@"
using System.Linq;
public class UIPresenter
{
    public void Initialize()
    {
        var setting = Object.FindObjectsByType<MenuButton>(FindObjectsSortMode.None).FirstOrDefault(x => {|VUA1022:x.name == ""SettingButton""|});
        var header = GetComponentsInChildren<Label>(true).Where(x => x.IsVisible).First(text => {|VUA1022:text.gameObject.name == ""Header""|});
        var visible = GetComponentsInChildren<Label>(true).Where(x => x.IsVisible).ToList();
        var user = users.First(x => x.name == ""a"");
        if (context.control.name == ""l"") Open();
    }
}");
        }

        [Fact]
        public Task 条件で探すものと_オブジェクトでないものは対象外()
        {
            return RuleTest.AnalyzeAsync<FindByNameAnalyzer>(@"
using System.Collections.Generic;
public class Catalog
{
    private readonly List<string> _names = new List<string>();
    public string Find(string id) => _names.Find(name => name == id);
    public void Load()
    {
        var shader = Shader.Find(""Sprites/Default"");
        var name = new Catalog().Find(""a"");
    }
}");
        }
    }
}
