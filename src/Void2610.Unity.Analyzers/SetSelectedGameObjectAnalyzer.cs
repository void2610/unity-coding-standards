using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SetSelectedGameObjectAnalyzer : DiagnosticAnalyzer
    {
        // フォーカスを管理するライブラリ (arinn) と選択を取り合うため、直接の呼び出しを警告する
        public static readonly DiagnosticDescriptor VUA1007 = new DiagnosticDescriptor(
            "VUA1007",
            "EventSystem.SetSelectedGameObject を直接呼んでいます",
            "SetSelectedGameObject を直接呼ばず、フォーカス管理ライブラリの仕組みで選んでください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1007);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsEditorOrTest(context.Node.SyntaxTree)) return;
            if (!(((InvocationExpressionSyntax)context.Node).Expression is MemberAccessExpressionSyntax access)) return;
            if (access.Name.Identifier.Text != "SetSelectedGameObject") return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1007, access.Name.GetLocation()));
        }
    }
}
