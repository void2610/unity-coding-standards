namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// RectTransform の位置や大きさを、ほかの部品が決めているかを見分ける。決められている値は、人が置き直しても戻る
    /// </summary>
    public static class LayoutDriver
    {
        private const string WORLD_SPACE = "2";

        private static readonly string[] Groups = { "HorizontalLayoutGroup", "VerticalLayoutGroup", "GridLayoutGroup" };

        // 部品と、その部品が動かす相手を指すフィールド
        private static readonly (string TypeName, string Property)[] Handles =
        {
            ("ScrollRect", "m_Content"), ("ScrollRect", "m_Viewport"), ("Slider", "m_FillRect"), ("Slider", "m_HandleRect"),
            ("Scrollbar", "m_HandleRect"), ("TMP_InputField", "m_TextViewport"), ("TMP_Dropdown", "m_Template"),
        };

        /// <summary>決めている部品の名前。自分で決めていれば null</summary>
        public static string? Of(ComponentNode rect)
        {
            var node = rect.Owner;
            var ancestors = GetAncestors(node).ToList();
            // いちばん外の Canvas は、描く先の大きさから Unity が決める
            if (node.Find(ComponentTypes.CANVAS) is { } canvas && canvas.Get("m_RenderMode") != WORLD_SPACE && !ancestors.Exists(ancestor => ancestor.Find(ComponentTypes.CANVAS) != null)) return ComponentTypes.CANVAS;
            // LayoutElement で外していれば、並べる部品の下でも自分で決める
            if (Array.Find(Groups, group => node.Parent?.Find(group) is { } layout && layout.Get("m_Enabled") != "0") is { } name && node.Find("LayoutElement")?.Get("m_IgnoreLayout") != "1") return name;

            return Array.Find(Handles, handle => ancestors.Exists(ancestor => ancestor.Find(handle.TypeName)?.GetComponent(handle.Property) == rect)).TypeName;
        }

        private static IEnumerable<GameObjectNode> GetAncestors(GameObjectNode node)
        {
            for (var ancestor = node.Parent; ancestor != null; ancestor = ancestor.Parent) yield return ancestor;
        }
    }
}
