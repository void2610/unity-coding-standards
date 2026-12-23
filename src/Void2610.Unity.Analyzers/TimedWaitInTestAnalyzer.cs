using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TimedWaitInTestAnalyzer : DiagnosticAnalyzer
    {
        // 秒数の待ちは速い環境では無駄に遅く、混んだ CI では足りずに落ちるため、テストとシナリオのファイルで警告する
        public static readonly DiagnosticDescriptor VUA5001 = new DiagnosticDescriptor(
            "VUA5001",
            "テストが秒数を待っています",
            "{0} で秒数を待たず、状態が変わるのを条件に待ってください",
            "Testing",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA5001);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
            context.RegisterSyntaxNodeAction(AnalyzeCreation, SyntaxKind.ObjectCreationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (!IsTarget(context.Node.SyntaxTree)) return;
            var expression = ((InvocationExpressionSyntax)context.Node).Expression;
            var method = expression is MemberAccessExpressionSyntax access ? access.Name.Identifier.Text : (expression as SimpleNameSyntax)?.Identifier.Text;
            var receiver = (expression as MemberAccessExpressionSyntax)?.Expression.ToString();
            if (method != "WaitSeconds" && !(method == "Delay" && (receiver == "UniTask" || receiver == "Task")) && !(method == "Sleep" && receiver == "Thread")) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA5001, expression.GetLocation(), method));
        }

        private static void AnalyzeCreation(SyntaxNodeAnalysisContext context)
        {
            if (!IsTarget(context.Node.SyntaxTree)) return;
            var type = ((ObjectCreationExpressionSyntax)context.Node).Type.ToString();
            if (type.EndsWith("WaitForSeconds") || type.EndsWith("WaitForSecondsRealtime")) context.ReportDiagnostic(Diagnostic.Create(VUA5001, context.Node.GetLocation(), type));
        }

        private static bool IsTarget(SyntaxTree tree) => !GeneratedCodeHelper.IsGenerated(tree) && SourcePathHelper.IsTest(tree);
    }
}
