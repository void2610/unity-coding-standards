using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Void2610.Unity.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class AliasMemberAnalyzer : DiagnosticAnalyzer
    {
        // 同じ型の public メンバーを、引数もそのままで呼ぶだけの public メンバーを警告する。入口が 2 つあると、どちらを使うべきか読み手が迷う
        public static readonly DiagnosticDescriptor VUA1011 = new DiagnosticDescriptor(
            "VUA1011",
            "別名なだけの public メンバーです",
            "'{0}' は '{1}' を呼ぶだけの別名です。消して、呼び出し側で '{1}' を使ってください",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(VUA1011);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeProperty, SyntaxKind.PropertyDeclaration);
        }

        private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var declaration = (MethodDeclarationSyntax)context.Node;
            if (!(OnlyExpression(declaration) is InvocationExpressionSyntax invocation) || !IsOwnMember(invocation.Expression)) return;
            if (!(context.SemanticModel.GetDeclaredSymbol(declaration) is IMethodSymbol method) || !IsPlainPublic(method)) return;
            if (!(context.SemanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol target) || !IsPublicOfSameType(method, target)) return;
            if (!SymbolEqualityComparer.Default.Equals(method.ReturnType, target.ReturnType) || target.Parameters.Length != method.Parameters.Length) return;

            var arguments = invocation.ArgumentList.Arguments;
            if (arguments.Count != method.Parameters.Length) return;
            for (var i = 0; i < arguments.Count; i++)
            {
                if (!(arguments[i].Expression is IdentifierNameSyntax name) || name.Identifier.Text != method.Parameters[i].Name) return;
                // 型が違う引数は、呼び出し側から元のメンバーを直接呼べるとは限らない
                if (!SymbolEqualityComparer.Default.Equals(method.Parameters[i].Type, target.Parameters[i].Type)) return;
            }

            context.ReportDiagnostic(Diagnostic.Create(VUA1011, declaration.Identifier.GetLocation(), method.Name, target.Name));
        }

        private static void AnalyzeProperty(SyntaxNodeAnalysisContext context)
        {
            if (GeneratedCodeHelper.IsGenerated(context.Node.SyntaxTree)) return;
            var declaration = (PropertyDeclarationSyntax)context.Node;
            if (declaration.ExpressionBody == null || !IsOwnMember(declaration.ExpressionBody.Expression)) return;
            if (!(context.SemanticModel.GetDeclaredSymbol(declaration) is IPropertySymbol property) || !IsPlainPublic(property)) return;
            if (!(context.SemanticModel.GetSymbolInfo(declaration.ExpressionBody.Expression).Symbol is IPropertySymbol target) || !IsPublicOfSameType(property, target)) return;
            if (!SymbolEqualityComparer.Default.Equals(property.Type, target.Type)) return;

            context.ReportDiagnostic(Diagnostic.Create(VUA1011, declaration.Identifier.GetLocation(), property.Name, target.Name));
        }

        private static ExpressionSyntax OnlyExpression(MethodDeclarationSyntax method)
        {
            if (method.ExpressionBody != null) return method.ExpressionBody.Expression;
            if (method.Body?.Statements.Count != 1) return null;

            return method.Body.Statements[0] switch
            {
                ExpressionStatementSyntax statement => statement.Expression,
                ReturnStatementSyntax statement => statement.Expression,
                _ => null,
            };
        }

        private static bool IsOwnMember(ExpressionSyntax expression)
        {
            return expression is IdentifierNameSyntax || expression is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax _ };
        }

        // override・virtual・インターフェースの実装は、その名前であること自体に意味がある
        private static bool IsPlainPublic(ISymbol symbol)
        {
            if (symbol.DeclaredAccessibility != Accessibility.Public || symbol.IsOverride || symbol.IsVirtual || symbol.IsAbstract) return false;
            var type = symbol.ContainingType;
            // dotnet format では Unity のインターフェースを解決できない。実装かもしれない OnXxx は見逃す側に倒す
            if (symbol.Name.StartsWith("On") && type.AllInterfaces.Any(i => i.TypeKind == TypeKind.Error)) return false;

            return !type.AllInterfaces.Any(i => i.GetMembers().Any(m => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(m), symbol)));
        }

        private static bool IsPublicOfSameType(ISymbol alias, ISymbol target)
        {
            if (SymbolEqualityComparer.Default.Equals(alias, target) || target.DeclaredAccessibility != Accessibility.Public || target.IsStatic != alias.IsStatic) return false;
            for (var type = alias.ContainingType; type != null; type = type.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(type, target.ContainingType)) return true;
            }

            return false;
        }
    }
}
