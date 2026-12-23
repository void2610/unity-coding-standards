using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ViewVisibilityAnalyzer : DiagnosticAnalyzer
    {
        // View の Show / Hide の中の SetActive を警告する。部品ごとの出し分けは対象外で、View 全体の出し消しだけを見る
        public static readonly DiagnosticDescriptor VUA1018 = new DiagnosticDescriptor(
            "VUA1018",
            "View の出し消しに SetActive を使っています",
            "{0} の出し消しに SetActive を使わず、CanvasGroup で切り替えてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private static readonly string[] VisibilityMethods = { "Show", "Hide", "ShowAsync", "HideAsync" };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1018);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        }

        private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;
            var method = (MethodDeclarationSyntax)context.Node;
            if (!VisibilityMethods.Contains(method.Identifier.Text)) return;
            if (!(method.Parent is ClassDeclarationSyntax type) || !type.Identifier.Text.EndsWith("View")) return;

            foreach (var invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (!(invocation.Expression is MemberAccessExpressionSyntax access) || access.Name.Identifier.Text != "SetActive") continue;
                if (!IsUnconditional(invocation) || IsLocal(access.Expression, context.SemanticModel)) continue;
                context.ReportDiagnostic(Diagnostic.Create(VUA1018, access.Name.GetLocation(), type.Identifier.Text));
            }
        }

        // 条件で値が変わる SetActive は、部品ごとの出し分け
        private static bool IsUnconditional(InvocationExpressionSyntax invocation)
        {
            return invocation.ArgumentList.Arguments.Count == 1 && invocation.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax;
        }

        // ローカル変数は、その場で作った一覧の行など
        private static bool IsLocal(ExpressionSyntax receiver, SemanticModel model)
        {
            while (receiver is MemberAccessExpressionSyntax access) receiver = access.Expression;
            return model.GetSymbolInfo(receiver).Symbol is ILocalSymbol;
        }
    }
}
