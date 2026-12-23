using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TupleSizeAnalyzer : DiagnosticAnalyzer
    {
        private const int MAX_ELEMENTS = 3;

        // 要素の多いタプルを警告 (名前の付いた型が無いまま値の束が広がり、何のまとまりか読み取れなくなる)
        public static readonly DiagnosticDescriptor VUA1005 = new DiagnosticDescriptor(
            "VUA1005",
            "タプルの要素が多すぎます",
            "タプルの要素が {0} 個あります。{1} 個までにし、それより多ければ record などの名前の付いた型にしてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1005);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeTuple, SyntaxKind.TupleType, SyntaxKind.TupleExpression);
        }

        private static void AnalyzeTuple(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var count = context.Node is TupleTypeSyntax type ? type.Elements.Count : ((TupleExpressionSyntax)context.Node).Arguments.Count;
            if (count <= MAX_ELEMENTS) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1005, context.Node.GetLocation(), count, MAX_ELEMENTS));
        }
    }
}
