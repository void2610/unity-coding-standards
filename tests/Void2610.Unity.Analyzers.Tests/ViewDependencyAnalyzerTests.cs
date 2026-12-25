using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class ViewDependencyAnalyzerTests
    {
        [Fact]
        public Task ロジックの型とInjectを検出()
        {
            return RuleTest.AnalyzeAsync<ViewDependencyAnalyzer>(@"
public class ShopView : MonoBehaviour
{
    private BookCoverService {|VUA1021:_service|};
    public EnemyPresenter {|VUA1021:Enemy|} { get; set; }
    private int _count;
    [Inject] public void {|VUA1021:Construct|}(PlaybackProgress progress) { }
}");
        }

        [Fact]
        public Task Viewでないものは対象外()
        {
            return RuleTest.AnalyzeAsync<ViewDependencyAnalyzer>(@"
public class ShopPresenter { private readonly BookCoverService _service; }
public class ShopLifetimeScope : MonoBehaviour { private BookCoverService _service; }
public class DebugShopView { private BookCoverService _service; }");
        }
    }
}
