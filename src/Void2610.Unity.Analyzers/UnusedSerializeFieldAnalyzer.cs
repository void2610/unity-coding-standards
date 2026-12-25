using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UnusedSerializeFieldAnalyzer : DiagnosticAnalyzer
    {
        // コードのどこにも出てこない [SerializeField] を警告する。インスペクターで値を入れても何も変わらず、使っている欄と見分けがつかない
        public static readonly DiagnosticDescriptor VUA1020 = new DiagnosticDescriptor(
            "VUA1020",
            "使っていない [SerializeField] があります",
            "[SerializeField] の '{0}' は使われていません。消してください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1020);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
            {
                // 公開しているフィールドは、ほかの型からも使われる
                var names = new Lazy<HashSet<string>>(() => ReadNames(start.Compilation.SyntaxTrees.Select(tree => tree.GetRoot(start.CancellationToken))));
                start.RegisterSymbolAction(symbol => AnalyzeType(symbol, names), SymbolKind.NamedType);
            });
        }

        private static void AnalyzeType(SymbolAnalysisContext context, Lazy<HashSet<string>> allNames)
        {
            var type = (INamedTypeSymbol)context.Symbol;
            var fields = type.GetMembers().OfType<IFieldSymbol>().Where(SerializeFieldHelper.IsSerializeField).ToList();
            if (fields.Count == 0 || GeneratedCodeHelper.IsGenerated(type)) return;

            // partial で分けた宣言も、まとめて見る
            var ownNames = ReadNames(type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(context.CancellationToken)));
            foreach (var field in fields.Where(field => !(field.DeclaredAccessibility == Accessibility.Private ? ownNames : allNames.Value).Contains(field.Name)))
                context.ReportDiagnostic(Diagnostic.Create(VUA1020, field.Locations[0], field.Name));
        }

        private static HashSet<string> ReadNames(IEnumerable<SyntaxNode> nodes) => new HashSet<string>(nodes.SelectMany(node => node.DescendantNodes()).OfType<IdentifierNameSyntax>().Select(name => name.Identifier.Text));
    }
}
