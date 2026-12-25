using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ExposedUiPartAnalyzer : DiagnosticAnalyzer
    {
        // 部品をそのまま渡すと、View の外からも見た目を変えられて、どこが変えたのか追えなくなる
        public static readonly DiagnosticDescriptor VUA1023 = new DiagnosticDescriptor(
            "VUA1023",
            "View が UI の部品を公開しています",
            "{0} が {1} をそのまま公開しています。押されたことは Observable で知らせ、見た目は View のメソッドで変えてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private static readonly HashSet<string> UiParts = new HashSet<string>
        {
            "Button", "MyButton", "Toggle", "Slider", "Scrollbar", "ScrollRect", "TMP_InputField", "TMP_Dropdown", "Selectable",
            "Image", "RawImage", "TextMeshProUGUI", "TMP_Text", "CanvasGroup",
            // 受け取った側は GetComponent で中の部品に届く。RectTransform は位置を測るために渡すことがあるので見ない
            "GameObject", "Transform",
        };

        // フォーカスの行き先を答える、画面に共通の口 (arinn の IFocusSource)
        private const string FocusSourceMember = "DefaultFocusElement";

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1023);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeMember, SymbolKind.Field, SymbolKind.Property);
        }

        private static void AnalyzeMember(SymbolAnalysisContext context)
        {
            var member = context.Symbol;
            if (member.DeclaredAccessibility != Accessibility.Public || member.IsOverride || member.Name == FocusSourceMember || !member.ContainingType.Name.EndsWith("View")) return;
            if (GeneratedCodeHelper.IsGenerated(member) || member.Locations.Any(location => location.SourceTree != null && SourcePathHelper.IsDevelopmentOnly(location.SourceTree))) return;

            var type = (member as IFieldSymbol)?.Type ?? ((IPropertySymbol)member).Type;
            if (UiParts.Contains(type.Name)) context.ReportDiagnostic(Diagnostic.Create(VUA1023, member.Locations[0], member.ContainingType.Name, type.Name));
        }
    }
}
