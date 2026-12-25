using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SerializedFieldWriteAnalyzer : DiagnosticAnalyzer
    {
        // 部品の [SerializeField] に実行時の値を書くと、Play 中に保存したシーンに残り、インスペクターで決めた値との見分けもつかなくなる
        public static readonly DiagnosticDescriptor VUA1024 = new DiagnosticDescriptor(
            "VUA1024",
            "[SerializeField] に実行時の値を書いています",
            "[SerializeField] の '{0}' に書かず、別の private フィールドに持ってください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        // エディタが呼ぶメソッド。インスペクターの値を整えるためにある
        private static readonly string[] EditorMethods = { "Reset", "OnValidate" };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1024);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeAssignment,
                SyntaxKind.SimpleAssignmentExpression, SyntaxKind.CoalesceAssignmentExpression, SyntaxKind.AddAssignmentExpression, SyntaxKind.SubtractAssignmentExpression,
                SyntaxKind.MultiplyAssignmentExpression, SyntaxKind.DivideAssignmentExpression, SyntaxKind.OrAssignmentExpression, SyntaxKind.AndAssignmentExpression);
            context.RegisterSyntaxNodeAction(AnalyzeIncrement,
                SyntaxKind.PreIncrementExpression, SyntaxKind.PreDecrementExpression, SyntaxKind.PostIncrementExpression, SyntaxKind.PostDecrementExpression);
        }

        private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context) => Report(context, ((AssignmentExpressionSyntax)context.Node).Left);

        private static void AnalyzeIncrement(SyntaxNodeAnalysisContext context)
        {
            Report(context, context.Node is PrefixUnaryExpressionSyntax prefix ? prefix.Operand : ((PostfixUnaryExpressionSyntax)context.Node).Operand);
        }

        private static void Report(SyntaxNodeAnalysisContext context, ExpressionSyntax target)
        {
            if (GeneratedCodeHelper.IsGenerated(target.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(target.SyntaxTree)) return;
            if (context.ContainingSymbol is IMethodSymbol method && EditorMethods.Contains(method.Name)) return;
            if (!(context.SemanticModel.GetSymbolInfo(target).Symbol is IFieldSymbol field) || !SerializeFieldHelper.IsSerializeField(field) || !UnityTypeHelper.IsMonoBehaviour(field.ContainingType)) return;

            // Text の m_Text のような参照先の DLL の欄は、そちらに private フィールドを足せず、継いだ型が書くために protected で開いてある
            if (field.DeclaringSyntaxReferences.IsEmpty) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1024, target.GetLocation(), field.Name));
        }
    }
}
