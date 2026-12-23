using System.Collections.Immutable;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class RuntimeUiConstructionAnalyzer : DiagnosticAnalyzer
    {
        // 実行時に組んだ UI は Prefab で見た目を確かめられず直せないため、UI の部品の AddComponent と typeof 付きの new GameObject を警告する
        public static readonly DiagnosticDescriptor VUA1008 = new DiagnosticDescriptor(
            "VUA1008",
            "UI の部品を実行時に組み立てています",
            "{0} を実行時に付けず、Prefab に置いて [SerializeField] で参照してください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1008);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
            context.RegisterSyntaxNodeAction(AnalyzeCreation, SyntaxKind.ObjectCreationExpression);
        }

        private static readonly HashSet<string> UiComponents = new HashSet<string>
        {
            "RectTransform", "Canvas", "CanvasScaler", "CanvasGroup", "GraphicRaycaster", "Image", "RawImage", "Text", "TextMeshProUGUI",
            "Button", "Toggle", "Slider", "Scrollbar", "ScrollRect", "Dropdown", "TMP_Dropdown", "InputField", "TMP_InputField", "Mask", "RectMask2D",
            "HorizontalLayoutGroup", "VerticalLayoutGroup", "GridLayoutGroup", "LayoutElement", "ContentSizeFitter", "AspectRatioFitter", "Outline", "Shadow",
        };

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            if (IsExcluded(context.Node.SyntaxTree)) return;
            var invocation = (InvocationExpressionSyntax)context.Node;
            var name = invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression as SimpleNameSyntax;
            if (name?.Identifier.Text != "AddComponent") return;

            if (name is GenericNameSyntax generic && generic.TypeArgumentList.Arguments.Count == 1)
                Report(context, generic.TypeArgumentList.Arguments[0], name.GetLocation());
            else
                ReportTypeOfArguments(context, invocation.ArgumentList);
        }

        private static void AnalyzeCreation(SyntaxNodeAnalysisContext context)
        {
            if (IsExcluded(context.Node.SyntaxTree)) return;
            var creation = (ObjectCreationExpressionSyntax)context.Node;
            if (SimpleName(creation.Type) == "GameObject" && creation.ArgumentList != null) ReportTypeOfArguments(context, creation.ArgumentList);
        }

        private static void ReportTypeOfArguments(SyntaxNodeAnalysisContext context, ArgumentListSyntax arguments)
        {
            foreach (var argument in arguments.Arguments)
            {
                if (argument.Expression is TypeOfExpressionSyntax typeOf) Report(context, typeOf.Type, typeOf.GetLocation());
            }
        }

        private static void Report(SyntaxNodeAnalysisContext context, TypeSyntax type, Location location)
        {
            var name = SimpleName(type);
            if (UiComponents.Contains(name)) context.ReportDiagnostic(Diagnostic.Create(VUA1008, location, name));
        }

        private static bool IsExcluded(SyntaxTree tree) => GeneratedCodeHelper.IsGenerated(tree) || SourcePathHelper.IsDevelopmentOnly(tree);

        private static string SimpleName(TypeSyntax type) => type is QualifiedNameSyntax qualified ? qualified.Right.Identifier.Text : (type as SimpleNameSyntax)?.Identifier.Text;
    }
}
