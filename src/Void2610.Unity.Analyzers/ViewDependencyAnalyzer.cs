using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ViewDependencyAnalyzer : DiagnosticAnalyzer
    {
        // View が持つのは見た目だけにする。ロジックを持つ型を持ったり Inject で受け取ったりすると、View が自分で判断し始める
        public static readonly DiagnosticDescriptor VUA1021 = new DiagnosticDescriptor(
            "VUA1021",
            "View がロジックの型を持っています",
            "{0} に {1} を持たせず、見せる値だけを渡してください。操作は Observable で知らせます",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private static readonly string[] LogicSuffixes = { "Presenter", "Service" };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1021);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeMember, SymbolKind.Field, SymbolKind.Property, SymbolKind.Method);
        }

        private static void AnalyzeMember(SymbolAnalysisContext context)
        {
            var member = context.Symbol;
            // 自動プロパティの裏のフィールドは、プロパティの側で見る
            if (member.IsImplicitlyDeclared || member.ContainingType?.Name.EndsWith("View") != true || !UnityTypeHelper.IsMonoBehaviour(member.ContainingType)) return;
            if (GeneratedCodeHelper.IsGenerated(member) || member.Locations.Any(location => location.SourceTree != null && SourcePathHelper.IsDevelopmentOnly(location.SourceTree))) return;

            var type = (member as IFieldSymbol)?.Type ?? (member as IPropertySymbol)?.Type;
            var logic = type != null && LogicSuffixes.Any(suffix => type.Name.EndsWith(suffix)) ? type.Name : SerializeFieldHelper.HasAttribute(member, "Inject") ? "[Inject]" : null;
            if (logic != null) context.ReportDiagnostic(Diagnostic.Create(VUA1021, member.Locations[0], member.ContainingType.Name, logic));
        }
    }
}
