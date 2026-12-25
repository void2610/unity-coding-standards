using System.Linq;
using Microsoft.CodeAnalysis;

namespace Void2610.Unity.Analyzers
{
    /// <summary>
    /// [SerializeField] のフィールドかを判定するヘルパー
    /// </summary>
    internal static class SerializeFieldHelper
    {
        internal static bool IsSerializeField(IFieldSymbol field) => HasAttribute(field, "SerializeField");

        // Unity を参照せずに走るので、属性の型は解決できず、書かれた名前のままになる
        internal static bool HasAttribute(ISymbol symbol, string name) => symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == name || attribute.AttributeClass?.Name == name + "Attribute");
    }
}
