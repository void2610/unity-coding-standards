using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MutualReferenceAnalyzer : DiagnosticAnalyzer
    {
        // 2 つの型が互いをフィールドか自動プロパティで持つ形を警告する。持たれる側は通知だけして、持つ側に判断させる
        public static readonly DiagnosticDescriptor VUA1006 = new DiagnosticDescriptor(
            "VUA1006",
            "2 つの型が互いを持ち合っています",
            "{0} と {1} が互いを持ち合っています。片方の参照をやめ、通知 (Observable) か値の受け渡しにしてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1006);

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

            var reported = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            foreach (var field in InstanceFields(type))
            {
                foreach (var held in HeldTypes(field.Type))
                {
                    if (!CanReport(type, held) || !InstanceFields(held).Any(f => HeldTypes(f.Type).Contains(type, SymbolEqualityComparer.Default))) continue;
                    if (!reported.Add(held)) continue;

                    // 自動プロパティの裏のフィールドは位置を持たないので、プロパティの位置に出す
                    context.ReportDiagnostic(Diagnostic.Create(VUA1006, (field.AssociatedSymbol ?? field).Locations[0], type.Name, held.Name));
                }
            }
        }

        private static bool CanReport(INamedTypeSymbol type, INamedTypeSymbol held)
        {
            if (!held.Locations.Any(l => l.IsInSource) || SymbolEqualityComparer.Default.Equals(type, held)) return false;
            // 組ごとに 1 回だけ、名前の順で先の型に出す
            if (string.CompareOrdinal(type.ToDisplayString(), held.ToDisplayString()) > 0) return false;

            return !IsNestedIn(type, held) && !IsNestedIn(held, type);
        }

        private static IEnumerable<IFieldSymbol> InstanceFields(INamedTypeSymbol type) => type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic);

        /// <summary>
        /// フィールドの型と、その要素・型引数のうちソースで定義されたもの
        /// </summary>
        private static IEnumerable<INamedTypeSymbol> HeldTypes(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array) return HeldTypes(array.ElementType);
            if (!(type is INamedTypeSymbol named)) return Enumerable.Empty<INamedTypeSymbol>();

            return new[] { named.OriginalDefinition }.Concat(named.TypeArguments.SelectMany(HeldTypes));
        }

        private static bool IsNestedIn(INamedTypeSymbol inner, INamedTypeSymbol outer)
        {
            for (var current = inner.ContainingType; current != null; current = current.ContainingType)
            {
                if (SymbolEqualityComparer.Default.Equals(current, outer)) return true;
            }

            return false;
        }
    }
}
