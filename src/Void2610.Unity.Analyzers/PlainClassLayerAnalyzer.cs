using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class PlainClassLayerAnalyzer : DiagnosticAnalyzer
    {
        // MonoBehaviour を継承するのは View だけにし、Presenter と Model を Unity の寿命から切り離す
        public static readonly DiagnosticDescriptor VUA1014 = new DiagnosticDescriptor(
            "VUA1014",
            "Presenter・Model が MonoBehaviour を継承しています",
            "{0} は MonoBehaviour を継承せず、ピュア C# のクラスにしてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1014);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        private static void AnalyzeType(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var type = (INamedTypeSymbol)context.Symbol;
            if (type.TypeKind != TypeKind.Class || (!type.Name.EndsWith("Presenter") && !type.Name.EndsWith("Model"))) return;
            if (!UnityTypeHelper.IsMonoBehaviour(type)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1014, type.Locations[0], type.Name));
        }
    }
}
