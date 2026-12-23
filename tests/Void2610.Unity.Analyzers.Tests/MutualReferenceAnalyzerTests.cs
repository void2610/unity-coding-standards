using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class MutualReferenceAnalyzerTests
    {
        [Fact]
        public Task 互いを持つ型を組ごとに1回検出()
        {
            return RuleTest.AnalyzeAsync<MutualReferenceAnalyzer>(@"
using System.Collections.Generic;

public class ReportView { private List<WordView> {|VUA1006:_words|}; }
public class WordView { private ReportView _view; }");
        }

        [Fact]
        public Task 自動プロパティも検出()
        {
            return RuleTest.AnalyzeAsync<MutualReferenceAnalyzer>(@"
public class A { public B {|VUA1006:Other|} { get; } }
public class B { private A[] _owners; }");
        }

        [Fact]
        public Task 片方向と入れ子は対象外()
        {
            return RuleTest.AnalyzeAsync<MutualReferenceAnalyzer>(@"
public class Owner { private Part _part; private Inner _inner; private class Inner { private Owner _owner; } }
public class Part { private int _value; public Owner Find() => null; }");
        }
    }
}
