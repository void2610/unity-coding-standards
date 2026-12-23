using System.Threading.Tasks;
using Xunit;
using Verify = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<
    Void2610.Unity.Analyzers.TupleSizeAnalyzer,
    Microsoft.CodeAnalysis.Testing.DefaultVerifier>;

namespace Void2610.Unity.Analyzers.Tests
{
    public class TupleSizeAnalyzerTests
    {
        [Fact]
        public async Task ThreeElements_NoDiagnostic()
        {
            var test = @"
public class Panel
{
    private (string Name, int Hp, int Block) _shown;
    public (int, int, int) Get() => (1, 2, 3);
}";
            await Verify.VerifyAnalyzerAsync(test);
        }

        [Fact]
        public async Task FieldWithFourElements_VUA1005()
        {
            var test = @"
public class Panel
{
    private {|#0:(string Name, int MaxHp, int Hp, int Block)|} _shown;
}";
            await Verify.VerifyAnalyzerAsync(test, Verify.Diagnostic("VUA1005").WithLocation(0).WithArguments(4, 3));
        }

        [Fact]
        public async Task ReturnTypeParameterAndTypeArgument_VUA1005()
        {
            var test = @"
using System.Collections.Generic;

public class Panel
{
    private readonly Queue<{|#0:(int, int, int, int)|}> _queue = new Queue<{|#1:(int, int, int, int)|}>();
    public {|#2:(int, int, int, int)|} Get() => default;
    public void Set({|#3:(int, int, int, int, int)|} value) { }
}";
            await Verify.VerifyAnalyzerAsync(test,
                Verify.Diagnostic("VUA1005").WithLocation(0).WithArguments(4, 3),
                Verify.Diagnostic("VUA1005").WithLocation(1).WithArguments(4, 3),
                Verify.Diagnostic("VUA1005").WithLocation(2).WithArguments(4, 3),
                Verify.Diagnostic("VUA1005").WithLocation(3).WithArguments(5, 3));
        }

        [Fact]
        public async Task ExpressionWithoutWrittenType_VUA1005()
        {
            // 型を書かないタプル → 検出
            var test = @"
public class Panel
{
    public void Show(int maxHp, int hp, int block, int stacks)
    {
        var current = {|#0:(maxHp, hp, block, stacks)|};
    }
}";
            await Verify.VerifyAnalyzerAsync(test, Verify.Diagnostic("VUA1005").WithLocation(0).WithArguments(4, 3));
        }

        [Fact]
        public async Task NestedTuples_CountedSeparately()
        {
            // 入れ子は 1 段ごとに数える → 検出なし
            var test = @"
public class Panel
{
    private ((int X, int Y) From, (int X, int Y) To, int Cost) _move;
}";
            await Verify.VerifyAnalyzerAsync(test);
        }
    }
}
