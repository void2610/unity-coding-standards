using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class GuaranteedReferenceNullCheckAnalyzer : DiagnosticAnalyzer
    {
        // 必ずある参照 (FindFirstObjectByType などの結果と、readonly で new したフィールド) の null チェックを警告する。無ければその場で例外にして原因を隠さない
        public static readonly DiagnosticDescriptor VUA1017 = new DiagnosticDescriptor(
            "VUA1017",
            "必ずある参照の null チェックは不要です",
            "'{0}' は必ずある参照です。null チェックを消し、無ければ例外で気付けるようにしてください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        private static readonly HashSet<string> FindMethods = new HashSet<string> { "FindFirstObjectByType", "FindAnyObjectByType", "FindObjectOfType" };
        private static readonly HashSet<string> CreationMethods = new HashSet<string> { "Awake", "OnEnable", "Start" };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1017);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
            {
                var guaranteedFields = new ConcurrentDictionary<ISymbol, bool>(SymbolEqualityComparer.Default);
                start.RegisterSyntaxNodeAction(c => AnalyzeNullCheck(c, guaranteedFields), NullCheckSyntax.Kinds);
            });
        }

        private static void AnalyzeNullCheck(SyntaxNodeAnalysisContext context, ConcurrentDictionary<ISymbol, bool> guaranteedFields)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree) || SourcePathHelper.IsDevelopmentOnly(context.Node.SyntaxTree)) return;

            foreach (var target in NullCheckSyntax.GetTargets(context.Node))
            {
                if (!(target is IdentifierNameSyntax) && !(target is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax _ })) continue;
                var symbol = context.SemanticModel.GetSymbolInfo(target).Symbol;
                var isGuaranteed = symbol is IFieldSymbol field && field.Type.SpecialType != SpecialType.System_Boolean ? guaranteedFields.GetOrAdd(field, _ => IsGuaranteed(field))
                    : symbol is ILocalSymbol local && IsFoundLocal(local);
                if (!isGuaranteed || GuardsLifetime(context.Node)) continue;

                context.ReportDiagnostic(Diagnostic.Create(VUA1017, target.GetLocation(), symbol.Name));
            }
        }

        private static bool IsGuaranteed(IFieldSymbol field)
        {
            var declarators = field.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<VariableDeclaratorSyntax>().ToList();
            var initializer = declarators.FirstOrDefault()?.Initializer?.Value;
            if (field.IsReadOnly && initializer is BaseObjectCreationExpressionSyntax) return true;
            if (IsFind(initializer)) return true;

            var assignments = field.ContainingType.DeclaringSyntaxReferences
                .SelectMany(r => r.GetSyntax().DescendantNodes().OfType<AssignmentExpressionSyntax>())
                .Where(a => IsNameOf(a.Left, field.Name))
                .ToList();
            // ほかの値や null も入るフィールドと、生成した後で遅れて取るフィールドは、null に意味がある
            return assignments.Count > 0 && assignments.All(a => a.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsFind(a.Right) && IsInCreation(a) && !IsLazy(a, field.Name));
        }

        private static bool IsFoundLocal(ILocalSymbol local)
        {
            return local.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<VariableDeclaratorSyntax>().Any(v => IsFind(v.Initializer?.Value));
        }

        private static bool IsFind(ExpressionSyntax expression)
        {
            if (!(expression is InvocationExpressionSyntax invocation)) return false;
            var name = invocation.Expression is MemberAccessExpressionSyntax access ? access.Name.Identifier.Text : (invocation.Expression as SimpleNameSyntax)?.Identifier.Text;

            return name != null && FindMethods.Contains(name);
        }

        private static bool IsNameOf(ExpressionSyntax expression, string name)
        {
            return (expression as IdentifierNameSyntax)?.Identifier.Text == name
                || (expression is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax _ } access && access.Name.Identifier.Text == name);
        }

        // 生成と同時に終わる所 (コンストラクタと、Unity が最初に呼ぶメソッド) での代入か
        private static bool IsInCreation(AssignmentExpressionSyntax assignment)
        {
            var member = assignment.FirstAncestorOrSelf<MemberDeclarationSyntax>();
            return member is ConstructorDeclarationSyntax || (member is MethodDeclarationSyntax method && CreationMethods.Contains(method.Identifier.Text));
        }

        // 同じメンバーの中で、代入より前に自分を見ていれば、無いときだけ探す形
        private static bool IsLazy(AssignmentExpressionSyntax assignment, string name)
        {
            var member = assignment.FirstAncestorOrSelf<MemberDeclarationSyntax>();
            return member != null && member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(n => n.Identifier.Text == name && n.SpanStart < assignment.SpanStart);
        }

        // Destroy の前と、待ちが取り消された後に通る finally では、参照の有無ではなく破棄済みかを確かめている
        private static bool GuardsLifetime(SyntaxNode node)
        {
            if (node.FirstAncestorOrSelf<FinallyClauseSyntax>() != null) return true;

            var ifStatement = node.FirstAncestorOrSelf<IfStatementSyntax>();
            return ifStatement != null && ifStatement.Statement.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => i.Expression.ToString().EndsWith("Destroy"));
        }
    }
}
