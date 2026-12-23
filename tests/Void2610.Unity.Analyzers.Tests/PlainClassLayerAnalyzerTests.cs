using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class PlainClassLayerAnalyzerTests
    {
        [Fact]
        public Task PresenterとModelの継承を検出()
        {
            return RuleTest.AnalyzeAsync<PlainClassLayerAnalyzer>(@"
public class {|VUA1014:TitlePresenter|} : MonoBehaviour { }
public class ServiceBase : MonoBehaviour { }
public class {|VUA1014:PlayerModel|} : ServiceBase { }");
        }

        [Fact]
        public Task Viewとピュアなクラスは対象外()
        {
            return RuleTest.AnalyzeAsync<PlainClassLayerAnalyzer>(@"
public class TitleView : MonoBehaviour { }
public class TitlePresenter : IDisposable { }");
        }
    }
}
