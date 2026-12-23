using Void2610.Unity.AssetLint.Yaml;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// RectTransform の位置や大きさを、ほかの部品が決めているかを見分ける。決められている値は、人が置き直しても戻る
    /// </summary>
    internal static class LayoutDriver
    {
        private static readonly string[] Groups = { "HorizontalLayoutGroup", "VerticalLayoutGroup", "GridLayoutGroup" };

        // 部品と、その部品が動かす相手を指すフィールド
        private static readonly (string TypeName, string Property)[] Handles =
        {
            ("ScrollRect", "m_Content"), ("ScrollRect", "m_Viewport"), ("Slider", "m_FillRect"), ("Slider", "m_HandleRect"),
            ("Scrollbar", "m_HandleRect"), ("TMP_InputField", "m_TextViewport"), ("TMP_Dropdown", "m_Template"),
        };

        public static string? Of(GameObjectNode node)
        {
            if (node.Has(ComponentTypes.CANVAS)) return ComponentTypes.CANVAS;
            // LayoutElement で外していれば、並べる部品の下でも自分で決める
            if (node.Parent is { } parent && OfChild(parent) is { } group && node.Find("LayoutElement")?.Source.Get("m_IgnoreLayout") != "1") return group;

            var self = node.Find(ComponentTypes.RECT_TRANSFORM)!.Source.FileId;
            for (var ancestor = node.Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                foreach (var (typeName, property) in Handles)
                {
                    if (ancestor.Find(typeName)?.Source.GetReference(property) is { } handle && handle.FileId == self) return typeName;
                }
            }
            return null;
        }

        public static string? OfChild(GameObjectNode parent) => Groups.FirstOrDefault(group => parent.Has(group));
    }
}
