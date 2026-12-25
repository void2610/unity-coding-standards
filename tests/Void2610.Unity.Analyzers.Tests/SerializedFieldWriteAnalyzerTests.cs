using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class SerializedFieldWriteAnalyzerTests
    {
        [Fact]
        public Task 実行時の代入を検出し_エディタが呼ぶメソッドは対象外()
        {
            return RuleTest.AnalyzeAsync<SerializedFieldWriteAnalyzer>(@"
public class TitleParallax : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private int height;
    [SerializeField] private int[] layers;
    private int _current;
    private void Awake()
    {
        {|VUA1024:targetCamera|} ??= Camera.main;
        {|VUA1024:this.height|} = 3;
        {|VUA1024:height|}++;
        _current = height;
        layers[0] = 1;
    }
    private void Reset() => targetCamera = GetComponent<Camera>();
    private void OnValidate() { height = 1; }
}");
        }

        [Fact]
        public Task 値を組み立てるデータの型は対象外()
        {
            return RuleTest.AnalyzeAsync<SerializedFieldWriteAnalyzer>(@"
public class PriceSetting
{
    [SerializeField] private int basePrice;
    public PriceSetting(int basePrice) { this.basePrice = basePrice; }
}");
        }
    }
}
