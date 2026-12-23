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
    public sealed class UnityObjectNullComparisonCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds =>
            ImmutableArray.Create("VUA3008");

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var diagnostic = context.Diagnostics[0];
            var comparison = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<BinaryExpressionSyntax>();
            if (comparison == null) return;

            var rewritten = SyntaxFactory.ParseExpression(UnityObjectNullComparisonAnalyzer.Rewrite(comparison, UnityObjectNullComparisonAnalyzer.GetTarget(comparison))).WithTriviaFrom(comparison);
            context.RegisterCodeFix(
                CodeAction.Create("暗黙の bool 変換に書き換え", _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(comparison, rewritten))), nameof(UnityObjectNullComparisonCodeFixProvider)),
                diagnostic);
        }
    }
}
