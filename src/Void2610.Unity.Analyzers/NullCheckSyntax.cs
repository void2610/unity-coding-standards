using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Void2610.Unity.Analyzers
{
    /// <summary>
    /// null を確かめている式を構文から取り出すヘルパー
    /// </summary>
    internal static class NullCheckSyntax
    {
        /// <summary>
        /// <see cref="GetTargets"/> に渡せるノードの種類
        /// </summary>
        internal static readonly SyntaxKind[] Kinds =
        {
            SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKind.ConditionalAccessExpression,
            SyntaxKind.CoalesceExpression, SyntaxKind.IsPatternExpression, SyntaxKind.IfStatement,
        };

        /// <summary>
        /// ノードが null を確かめている対象の式。確かめていなければ空
        /// </summary>
        internal static IEnumerable<ExpressionSyntax> GetTargets(SyntaxNode node)
        {
            switch (node)
            {
                case ConditionalAccessExpressionSyntax access:
                    return new[] { access.Expression };
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression):
                    return new[] { binary.Left };
                case BinaryExpressionSyntax binary:
                    if (IsNull(binary.Right)) return new[] { binary.Left };
                    return IsNull(binary.Left) ? new[] { binary.Right } : Enumerable.Empty<ExpressionSyntax>();
                case IsPatternExpressionSyntax pattern when IsNullPattern(pattern.Pattern):
                    return new[] { pattern.Expression };
                case IfStatementSyntax ifStatement:
                    return BareOperands(ifStatement.Condition);
                default:
                    return Enumerable.Empty<ExpressionSyntax>();
            }
        }

        // if (x) や if (!x && y) の、比較を書かずに真偽として使われた式
        private static IEnumerable<ExpressionSyntax> BareOperands(ExpressionSyntax condition)
        {
            switch (condition)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    return BareOperands(parenthesized.Expression);
                case PrefixUnaryExpressionSyntax not when not.IsKind(SyntaxKind.LogicalNotExpression):
                    return BareOperands(not.Operand);
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression):
                    return BareOperands(binary.Left).Concat(BareOperands(binary.Right));
                case IdentifierNameSyntax _:
                case MemberAccessExpressionSyntax _:
                    return new[] { condition };
                default:
                    return Enumerable.Empty<ExpressionSyntax>();
            }
        }

        private static bool IsNull(ExpressionSyntax expression) => expression.IsKind(SyntaxKind.NullLiteralExpression);

        private static bool IsNullPattern(PatternSyntax pattern)
        {
            if (pattern is UnaryPatternSyntax not) return IsNullPattern(not.Pattern);

            return pattern is ConstantPatternSyntax constant && IsNull(constant.Expression);
        }
    }
}
