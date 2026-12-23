using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// クリックやドラッグを受ける部品を見分ける
    /// </summary>
    internal static class PointerInput
    {
        // RaycastBlocker は、後ろへクリックを通さない覆いに付ける印
        private static readonly string[] BuiltIn = { "ScrollRect", "Scrollbar", "TMP_InputField", "TMP_Dropdown", "EventTrigger", "UnmaskRaycastFilter", "RaycastBlocker" };

        private static readonly string[] Interfaces =
        {
            "IPointerClickHandler", "IPointerDownHandler", "IPointerUpHandler", "IPointerEnterHandler", "IPointerExitHandler", "IPointerMoveHandler",
            "IInitializePotentialDragHandler", "IBeginDragHandler", "IDragHandler", "IEndDragHandler", "IDropHandler", "IScrollHandler", "ICanvasRaycastFilter",
        };

        /// <summary>自分が受けるか。Button などの Selectable は、Navigation の設定を持つことで見分ける</summary>
        public static bool IsReceiver(ComponentNode component) => component.Get("m_Navigation.m_Mode") != null || BuiltIn.Contains(component.TypeName) || component.Script?.Implements(Interfaces) == true;
    }
}
