using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Void2610.Unity.Analyzers
{
    [ExportCodeFixProvider(LanguageNames.CSharp), Shared]
    public sealed class CanvasGroupStateCodeFixProvider : CodeFixProvider
    {
        private const string EXTENSION_NAMESPACE = "Void2610.UnityTemplate";

        public override ImmutableArray<string> FixableDiagnosticIds =>
            ImmutableArray.Create("VUA1010");

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var diagnostic = context.Diagnostics[0];
            var statement = root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<ExpressionStatementSyntax>();
            if (!(statement?.Parent is BlockSyntax block)) return;
            var index = block.Statements.IndexOf(statement);
            if (!CanvasGroupStateAnalyzer.TryMatch(block.Statements, index, out var target, out var method)) return;

            // 途中の行に付いたコメントを消さない
            if (block.Statements.Skip(index + 1).Take(2).Any(s => s.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)))) return;

            var call = SyntaxFactory.ParseStatement($"{target}.{method}();").WithLeadingTrivia(statement.GetLeadingTrivia()).WithTrailingTrivia(block.Statements[index + 2].GetTrailingTrivia());
            var statements = block.Statements.Take(index).Concat(new[] { call }).Concat(block.Statements.Skip(index + 3));
            var newRoot = (CompilationUnitSyntax)root.ReplaceNode(block, block.WithStatements(SyntaxFactory.List(statements)));
            // 拡張メソッドの名前空間を開いていないファイルでは using も足す
            if (newRoot.Usings.All(u => u.Name.ToString() != EXTENSION_NAMESPACE))
                newRoot = newRoot.AddUsings(SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(" " + EXTENSION_NAMESPACE)).WithTrailingTrivia(SyntaxFactory.EndOfLine("\n")));

            context.RegisterCodeFix(
                CodeAction.Create("拡張メソッドに書き換え", _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)), nameof(CanvasGroupStateCodeFixProvider)),
                diagnostic);
        }
    }
}
