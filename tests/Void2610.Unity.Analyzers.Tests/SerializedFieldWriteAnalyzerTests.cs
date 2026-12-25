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
        public Task 参照先のDLLで宣言された欄は対象外()
        {
            const string LIBRARY = @"
namespace UnityEngine
{
    public class MonoBehaviour { }
    public sealed class SerializeField : System.Attribute { }
}
namespace UnityEngine.UI
{
    public class Text : UnityEngine.MonoBehaviour { [UnityEngine.SerializeField] protected string m_Text; }
}";
            return RuleTest.AnalyzeWithLibraryAsync<SerializedFieldWriteAnalyzer>(LIBRARY, @"
using UnityEngine;
using UnityEngine.UI;
public class PassageText : Text
{
    [SerializeField] private string title;
    private void Draw()
    {
        m_Text = title;
        {|VUA1024:title|} = m_Text;
    }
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
