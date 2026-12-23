using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DebugLogAnalyzer : DiagnosticAnalyzer
    {
        // Debug.Log は呼び出し元や重要度で絞り込めず製品のログにも残せないため、ロガーを使うよう警告する
        public static readonly DiagnosticDescriptor VUA1009 = new DiagnosticDescriptor(
            "VUA1009",
            "Debug.Log を使っています",
            "{0} を使わず、プロジェクトのロガーで出力してください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1009);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsEditorOrTest(context.Node.SyntaxTree)) return;
            if (!(((InvocationExpressionSyntax)context.Node).Expression is MemberAccessExpressionSyntax access)) return;
            if (!access.Name.Identifier.Text.StartsWith("Log") || !IsUnityDebug(access.Expression, context)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1009, access.GetLocation(), "Debug." + access.Name.Identifier.Text));
        }

        private static bool IsUnityDebug(ExpressionSyntax expression, SyntaxNodeAnalysisContext context)
        {
            if (expression is MemberAccessExpressionSyntax qualified) return qualified.Name.Identifier.Text == "Debug" && qualified.Expression.ToString().EndsWith("UnityEngine");
            if (!(expression is IdentifierNameSyntax identifier) || identifier.Identifier.Text != "Debug") return false;

            // 同じ名前の自作クラスや System.Diagnostics.Debug は対象外
            var symbol = context.SemanticModel.GetSymbolInfo(expression).Symbol;
            return symbol == null || symbol.ContainingNamespace?.ToDisplayString() == "UnityEngine";
        }
    }
}
