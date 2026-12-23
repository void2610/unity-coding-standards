using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class PolledFlagAnalyzer : DiagnosticAnalyzer
    {
        // 自分の bool フィールドを WaitUntil / WaitWhile で毎フレーム見張る形を警告する。完了そのものを待てば、フラグも毎フレームの確認も要らない
        public static readonly DiagnosticDescriptor VUA1015 = new DiagnosticDescriptor(
            "VUA1015",
            "自分のフラグを毎フレーム見張っています",
            "'{0}' を毎フレーム見張らず、UniTaskCompletionSource か Observable で完了を待ってください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1015);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var invocation = (InvocationExpressionSyntax)context.Node;
            if (!(invocation.Expression is MemberAccessExpressionSyntax access) || (access.Name.Identifier.Text != "WaitUntil" && access.Name.Identifier.Text != "WaitWhile")) return;
            if (invocation.ArgumentList.Arguments.Count == 0 || !(invocation.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax { Body: ExpressionSyntax body })) return;

            var operand = body is PrefixUnaryExpressionSyntax not && not.IsKind(SyntaxKind.LogicalNotExpression) ? not.Operand : body;
            if (!(context.SemanticModel.GetSymbolInfo(operand).Symbol is IFieldSymbol field) || field.Type.SpecialType != SpecialType.System_Boolean) return;
            if (!SymbolEqualityComparer.Default.Equals(field.ContainingType, context.ContainingSymbol?.ContainingType)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1015, operand.GetLocation(), field.Name));
        }
    }
}
