using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    /// <summary>
    /// 期待する検出を {|ID:...|} でソースに書いて確かめる。dotnet format と同じく、Unity の型が解決できないまま判定させる
    /// </summary>
    internal static class RuleTest
    {
        public const string PRODUCT_PATH = "/repo/Assets/Scripts/Sample.cs";

        public static Task AnalyzeAsync<TAnalyzer>(string source, string path = PRODUCT_PATH)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> { CompilerDiagnostics = CompilerDiagnostics.None };
            test.TestState.Sources.Add((path, source));
            return test.RunAsync();
        }

        /// <summary>library を DLL にして参照させ、ソースの無い型を使う形で確かめる</summary>
        public static Task AnalyzeWithLibraryAsync<TAnalyzer>(string library, string source)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            using var image = new MemoryStream();
            var compilation = CSharpCompilation.Create("Library", new[] { CSharpSyntaxTree.ParseText(library) },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            Assert.True(compilation.Emit(image).Success);
            var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> { CompilerDiagnostics = CompilerDiagnostics.None };
            test.TestState.Sources.Add((PRODUCT_PATH, source));
            test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromImage(image.ToArray()));
            return test.RunAsync();
        }

        public static Task FixAsync<TAnalyzer, TCodeFix>(string source, string fixedSource)
            where TAnalyzer : DiagnosticAnalyzer, new()
            where TCodeFix : CodeFixProvider, new()
        {
            var test = new CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> { CompilerDiagnostics = CompilerDiagnostics.None };
            test.TestState.Sources.Add((PRODUCT_PATH, source));
            test.FixedState.Sources.Add((PRODUCT_PATH, fixedSource));
            return test.RunAsync();
        }
    }
}
