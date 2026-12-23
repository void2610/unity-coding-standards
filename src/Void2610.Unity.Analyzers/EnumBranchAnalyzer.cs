using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class EnumBranchAnalyzer : DiagnosticAnalyzer
    {
        private const int MIN_BRANCHES = 3;

        // 同じ値を enum の定数と比べる if が 3 つ以上続く形を警告する。switch なら何で分けているかが 1 か所で分かり、分岐の漏れにも気付ける
        public static readonly DiagnosticDescriptor VUA3006 = new DiagnosticDescriptor(
            "VUA3006",
            "同じ enum を比べる if が続いています",
            "'{0}' を enum と比べる if が {1} 個続いています。switch にしてください",
            "Style",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA3006);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeIf, SyntaxKind.IfStatement);
        }

        private static void AnalyzeIf(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var ifStatement = (IfStatementSyntax)context.Node;
            if (ifStatement.Parent is ElseClauseSyntax) return;

            var target = ComparedTarget(ifStatement, context.SemanticModel);
            // 続きの途中から数え直さないよう、直前の if が同じ値を比べていたら先頭ではない
            if (target == null || (Previous(ifStatement) is IfStatementSyntax previous && target == ComparedTarget(previous, context.SemanticModel))) return;

            var count = Following(ifStatement).TakeWhile(i => ComparedTarget(i, context.SemanticModel) == target).Count();
            if (count >= MIN_BRANCHES) context.ReportDiagnostic(Diagnostic.Create(VUA3006, ifStatement.IfKeyword.GetLocation(), target, count));
        }

        /// <summary>
        /// else if の連なり、または並んで書かれた if。自分を先頭に含む
        /// </summary>
        private static IEnumerable<IfStatementSyntax> Following(IfStatementSyntax first)
        {
            if (first.Else != null)
            {
                for (var current = first; current != null; current = current.Else?.Statement as IfStatementSyntax)
                    yield return current;
                yield break;
            }

            if (!(first.Parent is BlockSyntax block)) yield break;
            for (var i = block.Statements.IndexOf(first); i < block.Statements.Count && block.Statements[i] is IfStatementSyntax { Else: null } next; i++)
                yield return next;
        }

        private static StatementSyntax Previous(IfStatementSyntax statement)
        {
            if (!(statement.Parent is BlockSyntax block)) return null;
            var index = block.Statements.IndexOf(statement);

            return index > 0 ? block.Statements[index - 1] : null;
        }

        // 条件の先頭 (&& の左端) が enum との比較なら、比べている値の式を返す
        private static string ComparedTarget(IfStatementSyntax ifStatement, SemanticModel model)
        {
            var condition = ifStatement.Condition;
            while (condition is BinaryExpressionSyntax and && and.IsKind(SyntaxKind.LogicalAndExpression)) condition = and.Left;
            if (!(condition is BinaryExpressionSyntax equals) || !equals.IsKind(SyntaxKind.EqualsExpression)) return null;
            if (IsEnumMember(equals.Right, model)) return equals.Left.ToString();

            return IsEnumMember(equals.Left, model) ? equals.Right.ToString() : null;
        }

        private static bool IsEnumMember(ExpressionSyntax expression, SemanticModel model)
        {
            return expression is MemberAccessExpressionSyntax && model.GetSymbolInfo(expression).Symbol is IFieldSymbol { IsConst: true } field && field.ContainingType.TypeKind == TypeKind.Enum;
        }
    }
}
