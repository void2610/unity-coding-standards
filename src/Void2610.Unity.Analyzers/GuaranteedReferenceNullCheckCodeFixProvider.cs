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
    public sealed class GuaranteedReferenceNullCheckCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds =>
            ImmutableArray.Create("VUA1017");

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var diagnostic = context.Diagnostics[0];
            var access = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>();
            // 戻り値を使う ?. と if の確認は、消した後の分岐を人が決める必要がある
            if (!(access?.Parent is ExpressionStatementSyntax)) return;

            var rewritten = SyntaxFactory.ParseExpression(access.Expression.ToString() + access.WhenNotNull).WithTriviaFrom(access);
            context.RegisterCodeFix(
                CodeAction.Create("?. を . に書き換え", _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(access, rewritten))), nameof(GuaranteedReferenceNullCheckCodeFixProvider)),
                diagnostic);
        }
    }
}
