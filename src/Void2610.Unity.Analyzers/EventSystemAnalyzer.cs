using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class EventSystemAnalyzer : DiagnosticAnalyzer
    {
        // C#標準のeventと、デリゲートのフィールド・プロパティ・宣言を警告する (報告のみ)。通知はR3のSubject、値の受け渡しは値そのものか小さな型で表す。
        // event/Action → Subject の変換は呼び出し側 (Invoke/+=/代入) の書き換えを伴う意味的リファクタで、
        // 宣言だけを機械的に置換するとコンパイル不能になるため自動修正 (CodeFix) は提供しない。手動で置換する。
        public static readonly DiagnosticDescriptor VUA1002 = new DiagnosticDescriptor(
            "VUA1002",
            "C#標準のイベント/デリゲートを使っています",
            "'{0}' はC#標準のイベント/デリゲートです。通知ならR3のSubject<T>、それ以外は値そのものや小さな型で渡してください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1002);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeField, SymbolKind.Field);
            context.RegisterSymbolAction(AnalyzeProperty, SymbolKind.Property);
            context.RegisterSymbolAction(AnalyzeEvent, SymbolKind.Event);
            context.RegisterSymbolAction(AnalyzeDelegateDeclaration, SymbolKind.NamedType);
        }

        private static void AnalyzeEvent(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var eventSymbol = (IEventSymbol)context.Symbol;

            // コンパイラ生成は除外
            if (eventSymbol.IsImplicitlyDeclared)
                return;

            context.ReportDiagnostic(
                Diagnostic.Create(VUA1002, eventSymbol.Locations[0], eventSymbol.Name));
        }

        private static void AnalyzeField(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var field = (IFieldSymbol)context.Symbol;

            // コンパイラ生成フィールドは除外（eventのバッキングフィールドなど）
            if (field.IsImplicitlyDeclared)
                return;

            if (HoldsDelegate(field.Type))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(VUA1002, field.Locations[0], field.Name));
            }
        }

        private static void AnalyzeProperty(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var property = (IPropertySymbol)context.Symbol;

            if (HoldsDelegate(property.Type))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(VUA1002, property.Locations[0], property.Name));
            }
        }

        private static void AnalyzeDelegateDeclaration(SymbolAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Symbol)) return;
            var type = (INamedTypeSymbol)context.Symbol;
            if (type.TypeKind == TypeKind.Delegate) context.ReportDiagnostic(Diagnostic.Create(VUA1002, type.Locations[0], type.Name));
        }

        /// <summary>
        /// デリゲートか、デリゲートを要素に持つ配列・コレクションか
        /// </summary>
        private static bool HoldsDelegate(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array) return HoldsDelegate(array.ElementType);
            if (type == null) return false;
            // UnityAction は dotnet format では解決できないので名前で見分ける
            if (type.TypeKind == TypeKind.Delegate || (type.TypeKind == TypeKind.Error && type.Name == "UnityAction")) return true;

            return type is INamedTypeSymbol named && named.TypeArguments.Any(HoldsDelegate);
        }
    }
}
