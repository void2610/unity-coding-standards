namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// オブジェクトの形。部品の種類と、子の形を文字列にして比べる
    /// </summary>
    internal static class ObjectShape
    {
        /// <summary>つまみや埋まる部分のように、決まった形の子を中に持つ標準の部品</summary>
        public static readonly string[] Widgets = { "Slider", "Scrollbar", "ScrollRect", "Toggle", "TMP_InputField", "TMP_Dropdown", "InputField", "Dropdown" };

        public static string Of(GameObjectNode node) => $"{Join(node.Components.Select(component => component.TypeName))}({string.Join(',', node.Children.Select(Of))})";

        /// <summary>入れている絵まで含めた形</summary>
        public static string WithImages(GameObjectNode node) => $"{Join(node.Components.Select(component => component.TypeName + component.GetReference("m_Sprite")?.Guid))}({string.Join(',', node.Children.Select(WithImages))})";

        private static string Join(IEnumerable<string> parts) => string.Join('+', parts.Order(StringComparer.Ordinal));
    }
}
