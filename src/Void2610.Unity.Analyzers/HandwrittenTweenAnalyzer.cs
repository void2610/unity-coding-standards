using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class HandwrittenTweenAnalyzer : DiagnosticAnalyzer
    {
        // ループの中で deltaTime を足しながら Lerp や Ease で補間する形を警告する。動く目標を追う SmoothDamp や、待つだけのループは対象外
        public static readonly DiagnosticDescriptor VUA1012 = new DiagnosticDescriptor(
            "VUA1012",
            "トゥイーンを手で書いています",
            "ループで補間を書かず、LitMotion を使ってください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1012);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeLoop, SyntaxKind.WhileStatement, SyntaxKind.ForStatement, SyntaxKind.DoStatement);
        }

        private static void AnalyzeLoop(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var nodes = context.Node.DescendantNodes().ToList();
            var waitsFrame = nodes.Any(n => n is AwaitExpressionSyntax || n.IsKind(SyntaxKind.YieldReturnStatement));
            var addsDeltaTime = nodes.OfType<AssignmentExpressionSyntax>().Any(a => a.IsKind(SyntaxKind.AddAssignmentExpression) && IsDeltaTime(a.Right));
            var interpolates = nodes.OfType<InvocationExpressionSyntax>().Any(IsInterpolation);
            if (!waitsFrame || !addsDeltaTime || !interpolates) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1012, context.Node.GetFirstToken().GetLocation()));
        }

        private static bool IsDeltaTime(ExpressionSyntax expression)
        {
            return expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.Text == "deltaTime" || i.Identifier.Text == "unscaledDeltaTime");
        }

        private static bool IsInterpolation(InvocationExpressionSyntax invocation)
        {
            var name = invocation.Expression is MemberAccessExpressionSyntax access ? access.Name.Identifier.Text : (invocation.Expression as SimpleNameSyntax)?.Identifier.Text;
            return name != null && (name.Contains("Lerp") || name.StartsWith("Ease") || name == "SmoothStep");
        }
    }
}
