using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SingleStatementIfAnalyzer : DiagnosticAnalyzer
    {
        private const int MAX_COLUMNS = 120;

        // else が無く本体が 1 文の if は 1 行で書く。1 行にすると 120 桁を超えるものと、途中にコメントがあるものは対象外 (return などのガード節は VUA3004)
        public static readonly DiagnosticDescriptor VUA3007 = new DiagnosticDescriptor(
            "VUA3007",
            "1 文だけの if は 1 行で記述してください",
            "1 文だけの if '{0}' は 1 行で記述してください",
            "Style",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA3007);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeIfStatement, SyntaxKind.IfStatement);
        }

        private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var ifStatement = (IfStatementSyntax)context.Node;
            if (ifStatement.Else != null || ifStatement.Parent is ElseClauseSyntax || IsSingleLine(ifStatement)) return;

            var statement = GetOnlyStatement(ifStatement);
            if (statement == null || !IsSingleLine(statement) || !IsSingleLine(ifStatement.Condition) || HasInnerComment(ifStatement)) return;

            var column = ifStatement.GetLocation().GetLineSpan().StartLinePosition.Character;
            if (column + $"if ({ifStatement.Condition}) {statement}".Length > MAX_COLUMNS) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA3007, ifStatement.IfKeyword.GetLocation(), ifStatement.Condition.ToString()));
        }

        /// <summary>
        /// 本体が式の 1 文だけなら返す
        /// </summary>
        internal static StatementSyntax GetOnlyStatement(IfStatementSyntax ifStatement)
        {
            var statement = ifStatement.Statement is BlockSyntax { Statements: { Count: 1 } } block ? block.Statements[0] : ifStatement.Statement;
            return statement is ExpressionStatementSyntax || statement.IsKind(SyntaxKind.YieldReturnStatement) ? statement : null;
        }

        private static bool IsSingleLine(SyntaxNode node)
        {
            var span = node.GetLocation().GetLineSpan();
            return span.StartLinePosition.Line == span.EndLinePosition.Line;
        }

        private static bool HasInnerComment(IfStatementSyntax ifStatement)
        {
            return ifStatement.DescendantTrivia().Any(t => ifStatement.Span.Contains(t.Span) && !t.IsKind(SyntaxKind.WhitespaceTrivia) && !t.IsKind(SyntaxKind.EndOfLineTrivia));
        }
    }
}
