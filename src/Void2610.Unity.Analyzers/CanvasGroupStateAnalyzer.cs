using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CanvasGroupStateAnalyzer : DiagnosticAnalyzer
    {
        // CanvasGroup の 3 つの値を並べて代入し、全部出すか全部隠す形を警告する。拡張メソッドの Show / Hide と同じ意味になるものだけを対象にする
        public static readonly DiagnosticDescriptor VUA1010 = new DiagnosticDescriptor(
            "VUA1010",
            "CanvasGroup の状態を 1 つずつ代入しています",
            "CanvasGroup の 3 つの値を並べて代入せず、拡張メソッドの {0}() を使ってください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1010);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeBlock, SyntaxKind.Block);
        }

        private static void AnalyzeBlock(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            // 拡張メソッド自身の実装は、同じ 3 行を書くしかない
            if (context.Node.Ancestors().OfType<ClassDeclarationSyntax>().Any(c => c.Identifier.Text == "CanvasGroupExtensions")) return;

            var statements = ((BlockSyntax)context.Node).Statements;
            for (var i = 0; i + 2 < statements.Count; i++)
            {
                if (!TryMatch(statements, i, out _, out var method)) continue;
                context.ReportDiagnostic(Diagnostic.Create(VUA1010, statements[i].GetLocation(), method));
                i += 2;
            }
        }

        /// <summary>
        /// index から 3 文が、同じ CanvasGroup を全部出すか全部隠す代入なら、その対象と置き換えるメソッド名を返す
        /// </summary>
        internal static bool TryMatch(SyntaxList<StatementSyntax> statements, int index, out ExpressionSyntax target, out string method)
        {
            target = null;
            method = null;
            string alpha = null, interactable = null, blocksRaycasts = null;
            for (var i = index; i < index + 3; i++)
            {
                if (!(statements[i] is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }) || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)) return false;
                if (!(assignment.Left is MemberAccessExpressionSyntax access)) return false;
                if (target != null && !target.IsEquivalentTo(access.Expression, topLevel: false)) return false;

                target ??= access.Expression;
                var value = assignment.Right.ToString().TrimEnd('f');
                switch (access.Name.Identifier.Text)
                {
                    case "alpha": alpha = value; break;
                    case "interactable": interactable = value; break;
                    case "blocksRaycasts": blocksRaycasts = value; break;
                    default: return false;
                }
            }

            if ((alpha == "1" || alpha == "1.0") && interactable == "true" && blocksRaycasts == "true") method = "Show";
            if ((alpha == "0" || alpha == "0.0") && interactable == "false" && blocksRaycasts == "false") method = "Hide";
            return method != null;
        }
    }
}
