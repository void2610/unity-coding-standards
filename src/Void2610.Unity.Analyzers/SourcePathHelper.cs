using System;
using Microsoft.CodeAnalysis;

namespace Void2610.Unity.Analyzers
{
    /// <summary>
    /// ファイルの置き場所から、製品に入らないコードかを判定するヘルパー
    /// </summary>
    internal static class SourcePathHelper
    {
        /// <summary>
        /// エディタ拡張・デバッグ機能・テストのファイルか
        /// </summary>
        internal static bool IsDevelopmentOnly(SyntaxTree tree)
        {
            var path = Normalize(tree);
            return path.Contains("/Editor/") || path.Contains("/Debug/") || IsTest(tree);
        }

        /// <summary>
        /// エディタ拡張かテストのファイルか
        /// </summary>
        internal static bool IsEditorOrTest(SyntaxTree tree) => Normalize(tree).Contains("/Editor/") || IsTest(tree);

        /// <summary>
        /// テストかシナリオのファイルか
        /// </summary>
        internal static bool IsTest(SyntaxTree tree)
        {
            var path = Normalize(tree);
            return path.Contains("/Tests/")
                || path.EndsWith("Test.cs", StringComparison.Ordinal)
                || path.EndsWith("Tests.cs", StringComparison.Ordinal)
                || path.EndsWith("Scenarios.cs", StringComparison.Ordinal);
        }

        private static string Normalize(SyntaxTree tree) => "/" + (tree.FilePath ?? string.Empty).Replace('\\', '/');
    }
}
