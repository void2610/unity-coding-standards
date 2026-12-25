using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FindByNameAnalyzer : DiagnosticAnalyzer
    {
        // 名前で探すと、Prefab やシーンの名前を直しただけで、コンパイルは通ったまま実行時に壊れる
        public static readonly DiagnosticDescriptor VUA1022 = new DiagnosticDescriptor(
            "VUA1022",
            "オブジェクトを名前で探しています",
            "{0} で名前から探さず、[SerializeField] で参照してください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private static readonly ImmutableHashSet<string> Searches = ImmutableHashSet.Create(
            "FindObjectsByType", "FindObjectsOfType", "GetComponents", "GetComponentsInChildren", "GetComponentsInParent", "GetRootGameObjects");

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1022);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
            context.RegisterSyntaxNodeAction(AnalyzeComparison, SyntaxKind.EqualsExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;
            var invocation = (InvocationExpressionSyntax)context.Node;
            if (!(invocation.Expression is MemberAccessExpressionSyntax access) || invocation.ArgumentList.Arguments.Count != 1) return;

            var name = access.Name.Identifier.Text;
            if (name != "Find" && name != "FindWithTag" && name != "FindGameObjectWithTag" && name != "FindGameObjectsWithTag") return;
            // List.Find などは条件を渡すので、文字列を渡すものだけを見る
            if (context.SemanticModel.GetTypeInfo(invocation.ArgumentList.Arguments[0].Expression).Type?.SpecialType != SpecialType.System_String) return;
            if (context.SemanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol || IsOtherType(access.Expression, context.SemanticModel)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1022, access.Name.GetLocation(), name));
        }

        // 種類で探したものの中から、名前の合うものを選ぶ書き方 (FindObjectsByType<T>().First(x => x.name == "..."))
        private static void AnalyzeComparison(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;
            var comparison = (BinaryExpressionSyntax)context.Node;
            if (!IsName(comparison.Left) && !IsName(comparison.Right)) return;
            if (!(comparison.FirstAncestorOrSelf<LambdaExpressionSyntax>()?.Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax query } })) return;

            if (GetSearch(query) is { } search) context.ReportDiagnostic(Diagnostic.Create(VUA1022, comparison.GetLocation(), search));
        }

        private static bool IsName(ExpressionSyntax expression) => expression is MemberAccessExpressionSyntax { Name: { Identifier: { Text: "name" } } };

        private static string GetSearch(InvocationExpressionSyntax query)
        {
            for (var call = query; call != null; call = (call.Expression as MemberAccessExpressionSyntax)?.Expression as InvocationExpressionSyntax)
            {
                var name = ((call.Expression as MemberAccessExpressionSyntax)?.Name ?? call.Expression as SimpleNameSyntax)?.Identifier.Text;
                if (name != null && Searches.Contains(name)) return name;
            }
            return null;
        }

        // Unity の型は解決できないので、大文字で始まる見つからない名前は型とみなす。Shader.Find などは、オブジェクトを探すものではない
        private static bool IsOtherType(ExpressionSyntax receiver, SemanticModel model)
        {
            return receiver is IdentifierNameSyntax { Identifier: { Text: var text } } && text != "GameObject" && char.IsUpper(text[0]) && model.GetSymbolInfo(receiver).Symbol == null;
        }
    }
}
