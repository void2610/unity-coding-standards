using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class ExposedUiPartAnalyzerTests
    {
        [Fact]
        public Task 部品の公開を検出し_通知と値と継承元の約束は対象外()
        {
            return RuleTest.AnalyzeAsync<ExposedUiPartAnalyzer>(@"
public class TitleView : WindowBase
{
    private Button startButton;
    public Button {|VUA1023:StartButton|} => startButton;
    public Image {|VUA1023:icon|};
    public Observable<Unit> OnStartClicked => startButton.OnClickAsObservable();
    public GameObject DefaultFocusElement => startButton.gameObject;
    public GameObject {|VUA1023:FocusTarget|} => startButton.gameObject;
    public Transform {|VUA1023:ItemContainer|} => itemContainer;
    public RectTransform GuideArea => guideArea;
    protected Button CloseButton => startButton;
    public override Selectable First => startButton;
}
public class WindowBase { public virtual Selectable First => null; }
public class ButtonFactory { public Button Create() => null; public Button Last { get; }  }");
        }
    }
}
