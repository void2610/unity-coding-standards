using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SelfTypedConfigAnalyzer : DiagnosticAnalyzer
    {
        // 同じ型の設定を入れ子にすると、どの段の値が効くのか分からず、中の設定にも同じ欄が出続けるため警告する
        public static readonly DiagnosticDescriptor VUA1016 = new DiagnosticDescriptor(
            "VUA1016",
            "設定データが自分と同じ型の設定を持っています",
            "{0} は自分と同じ型の {1} を持っています。場面ごとの設定は別の型に持たせてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1016);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeField, SymbolKind.Field);
        }

        private static void AnalyzeField(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var field = (IFieldSymbol)context.Symbol;
            if (field.IsStatic || field.IsImplicitlyDeclared || !SymbolEqualityComparer.Default.Equals(field.Type, field.ContainingType)) return;
            if (!UnityTypeHelper.IsScriptableObject(field.ContainingType) || !IsSerialized(field)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1016, field.Locations[0], field.ContainingType.Name, field.Name));
        }

        private static bool IsSerialized(IFieldSymbol field)
        {
            return field.DeclaredAccessibility == Accessibility.Public
                || field.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializeField" || a.AttributeClass?.Name == "SerializeFieldAttribute");
        }
    }
}
