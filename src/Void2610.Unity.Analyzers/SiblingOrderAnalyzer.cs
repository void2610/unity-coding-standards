using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SiblingOrderAnalyzer : DiagnosticAnalyzer
    {
        // 描く順は Prefab の並びで決める。実行時に並びを変えると、どちらが前に出るかをコードまで追わないと分からない
        public static readonly DiagnosticDescriptor VUA1019 = new DiagnosticDescriptor(
            "VUA1019",
            "兄弟の順番をコードで変えています",
            "'{0}' で描く順を変えず、Prefab に置いた順番で決めてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1019);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;

            var name = GetName(((InvocationExpressionSyntax)context.Node).Expression);
            if (name == null || !IsSiblingOrderMethod(name.Identifier.Text)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1019, name.GetLocation(), name.Identifier.Text));
        }

        private static SimpleNameSyntax GetName(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case MemberAccessExpressionSyntax access: return access.Name;
                // transform?.SetAsLastSibling() の形
                case MemberBindingExpressionSyntax binding: return binding.Name;
                default: return null;
            }
        }

        private static bool IsSiblingOrderMethod(string name) => name == "SetSiblingIndex" || name == "SetAsFirstSibling" || name == "SetAsLastSibling";
    }
}
