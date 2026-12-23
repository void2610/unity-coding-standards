using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FormerlySerializedAsAnalyzer : DiagnosticAnalyzer
    {
        // 改名の跡がコードに残り続けるため、属性で読み替えずアセットのキーを直すよう警告する
        public static readonly DiagnosticDescriptor VUA1013 = new DiagnosticDescriptor(
            "VUA1013",
            "[FormerlySerializedAs] を使っています",
            "[FormerlySerializedAs] を付けず、アセット側のキーを書き換えてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1013);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
        }

        private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var name = ((AttributeSyntax)context.Node).Name;
            var identifier = (name is QualifiedNameSyntax qualified ? qualified.Right : name as SimpleNameSyntax)?.Identifier.Text;
            if (identifier != "FormerlySerializedAs" && identifier != "FormerlySerializedAsAttribute") return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1013, context.Node.GetLocation()));
        }
    }
}
