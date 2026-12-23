using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ControlCharacterAnalyzer : DiagnosticAnalyzer
    {
        // 生の NUL などが混ざると Git がバイナリとみなし、差分が読めなくなるため警告する
        public static readonly DiagnosticDescriptor VUA3009 = new DiagnosticDescriptor(
            "VUA3009",
            "ソースに生の制御文字があります",
            "制御文字 U+{0} を生で書かず、エスケープで書いてください",
            "Style",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA3009);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxTreeAction(AnalyzeTree);
        }

        private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Tree)) return;
            var text = context.Tree.GetText(context.CancellationToken);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (!char.IsControl(c) || c == '\t' || c == '\r' || c == '\n') continue;
                context.ReportDiagnostic(Diagnostic.Create(VUA3009, Location.Create(context.Tree, new TextSpan(i, 1)), ((int)c).ToString("X4")));
            }
        }
    }
}
