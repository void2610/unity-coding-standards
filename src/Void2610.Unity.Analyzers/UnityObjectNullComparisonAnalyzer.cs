using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UnityObjectNullComparisonAnalyzer : DiagnosticAnalyzer
    {
        // Unity のオブジェクトの有無は if (x) / if (!x) で見る。条件として使われた比較だけを対象にし、bool の値が要る代入・戻り値・引数は対象外
        public static readonly DiagnosticDescriptor VUA3008 = new DiagnosticDescriptor(
            "VUA3008",
            "Unity のオブジェクトを null と比べています",
            "Unity のオブジェクトは null と比べず、'{0}' と書いてください",
            "Style",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA3008);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeComparison, SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression);
        }

        private static void AnalyzeComparison(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var comparison = (BinaryExpressionSyntax)context.Node;
            var target = GetTarget(comparison);
            if (target == null || !IsCondition(comparison) || !UnityTypeHelper.IsUnityObject(context.SemanticModel.GetTypeInfo(target).Type)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA3008, comparison.GetLocation(), Rewrite(comparison, target)));
        }

        internal static ExpressionSyntax GetTarget(BinaryExpressionSyntax comparison)
        {
            if (comparison.Right.IsKind(SyntaxKind.NullLiteralExpression)) return comparison.Left;
            return comparison.Left.IsKind(SyntaxKind.NullLiteralExpression) ? comparison.Right : null;
        }

        /// <summary>
        /// 比較を暗黙の bool 変換に書き換えた式の文字列
        /// </summary>
        internal static string Rewrite(BinaryExpressionSyntax comparison, ExpressionSyntax target)
        {
            if (comparison.IsKind(SyntaxKind.NotEqualsExpression)) return target.ToString();
            var isPrimary = target is IdentifierNameSyntax || target is MemberAccessExpressionSyntax || target is InvocationExpressionSyntax || target is ElementAccessExpressionSyntax || target is ParenthesizedExpressionSyntax;

            return isPrimary ? $"!{target}" : $"!({target})";
        }

        private static bool IsCondition(ExpressionSyntax expression)
        {
            switch (expression.Parent)
            {
                case ParenthesizedExpressionSyntax parenthesized: return IsCondition(parenthesized);
                case PrefixUnaryExpressionSyntax not when not.IsKind(SyntaxKind.LogicalNotExpression): return true;
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression): return true;
                case IfStatementSyntax _:
                case WhileStatementSyntax _:
                case DoStatementSyntax _:
                case WhenClauseSyntax _: return true;
                case ForStatementSyntax loop: return loop.Condition == expression;
                case ConditionalExpressionSyntax conditional: return conditional.Condition == expression;
                default: return false;
            }
        }
    }
}
