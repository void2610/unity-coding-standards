namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// RectTransform の位置や大きさを、ほかの部品が決めているかを見分ける。決められている値は、人が置き直しても戻る
    /// </summary>
    public static class LayoutDriver
    {
        private const string AUTO_HIDE_AND_EXPAND_VIEWPORT = "2";

        // AspectRatioFitter の、親に収める・親を覆う設定。アンカーも大きさも書き換える
        private static readonly string[] FitsParent = { "3", "4" };

        /// <summary>子を並べる部品</summary>
        public static readonly string[] Groups = { "HorizontalLayoutGroup", "VerticalLayoutGroup", "GridLayoutGroup" };

        // 部品と、その部品が動かす相手を指すフィールド
        private static readonly (string TypeName, string Property)[] Handles =
        {
            ("ScrollRect", "m_Content"), ("ScrollRect", "m_Viewport"), ("Slider", "m_FillRect"), ("Slider", "m_HandleRect"),
            ("Scrollbar", "m_HandleRect"), ("TMP_InputField", "m_TextViewport"), ("TMP_Dropdown", "m_Template"), ("Dropdown", "m_Template"),
        };

        // ScrollRect が長さを決めるスクロールバー。「出ている間だけ枠を縮める」設定のときに限る
        private static readonly (string Visibility, string Property)[] Scrollbars =
        {
            ("m_HorizontalScrollbarVisibility", "m_HorizontalScrollbar"), ("m_VerticalScrollbarVisibility", "m_VerticalScrollbar"),
        };

        /// <summary>LayoutElement で、親の並びから外しているか</summary>
        public static bool IgnoresLayout(GameObjectNode node) => node.Find("LayoutElement")?.Get("m_IgnoreLayout") == "1";

        /// <summary>ほかの部品が決めているか</summary>
        public static bool IsDriven(ComponentNode rect)
        {
            var node = rect.Owner;
            // いちばん外の Canvas は、描く先の大きさから Unity が決める
            if (node.Find(ComponentTypes.CANVAS) is { } canvas && Canvases.IsScreenRoot(canvas)) return true;
            if (FitsParent.Contains(node.Find("AspectRatioFitter")?.Get("m_AspectMode"))) return true;
            if (!IgnoresLayout(node) && node.Parent?.Components.Any(component => Groups.Contains(component.TypeName) && component.Get("m_Enabled") != "0") == true) return true;
            // つまみの動ける範囲は、長さの変わるスクロールバーに付いていく
            if (IsScrollbar(node) || node.Parent != null && IsScrollbar(node.Parent)) return true;

            return Array.Exists(Handles, handle => node.Ancestors.Any(ancestor => ancestor.Find(handle.TypeName)?.GetComponent(handle.Property) == rect));
        }

        private static bool IsScrollbar(GameObjectNode node)
        {
            return node.Ancestors.Any(ancestor => ancestor.Find("ScrollRect") is { } scroll
                && Array.Exists(Scrollbars, bar => scroll.Get(bar.Visibility) == AUTO_HIDE_AND_EXPAND_VIEWPORT && scroll.GetComponent(bar.Property)?.Owner == node));
        }
    }
}
