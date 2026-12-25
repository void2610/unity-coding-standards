using System;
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
    public sealed class UncancellableWaitAnalyzer : DiagnosticAnalyzer
    {
        // 止められない待ちは、待つ間に画面やシーンを閉じても続きが動き、壊れた部品に触って例外になる
        public static readonly DiagnosticDescriptor VUA1025 = new DiagnosticDescriptor(
            "VUA1025",
            "待ちに CancellationToken を渡していません",
            "{0} に CancellationToken を渡し、画面やシーンを閉じたら止まるようにしてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private const string TOKEN_TYPE = "CancellationToken";

        private static readonly HashSet<string> Waits = new HashSet<string>
        {
            "Delay", "DelayFrame", "Yield", "NextFrame", "WaitUntil", "WaitWhile", "WaitUntilValueChanged", "WaitForSeconds", "WaitForFixedUpdate", "WaitForEndOfFrame",
        };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1025);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;
            var invocation = (InvocationExpressionSyntax)context.Node;
            if (!(invocation.Expression is MemberAccessExpressionSyntax access)) return;

            var name = access.Name.Identifier.Text;
            var isWait = name == "ToUniTask" || Waits.Contains(name) && access.Expression is IdentifierNameSyntax { Identifier: { Text: "UniTask" } };
            if (!isWait || invocation.ArgumentList.Arguments.Any(argument => IsToken(argument.Expression, context.SemanticModel))) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1025, access.Name.GetLocation(), name));
        }

        // UniTask や Unity のメソッドが返すトークンは型が解決できないので、名前でも見分ける
        private static bool IsToken(ExpressionSyntax expression, SemanticModel model)
        {
            if (model.GetTypeInfo(expression).Type?.Name == TOKEN_TYPE) return true;

            var value = expression is InvocationExpressionSyntax call ? call.Expression : expression;
            var name = (value as MemberAccessExpressionSyntax)?.Name.Identifier.Text ?? (value as IdentifierNameSyntax)?.Identifier.Text;
            return name != null && (name == "ct" || name.EndsWith("Ct") || name.IndexOf("token", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
