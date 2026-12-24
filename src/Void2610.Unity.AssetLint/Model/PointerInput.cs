namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// クリックやドラッグを受ける部品の見分け方
    /// </summary>
    public static class PointerInput
    {
        // RaycastBlocker は、後ろへクリックを通さない覆いに付ける印
        private static readonly string[] BuiltIn = { "ScrollRect", "Scrollbar", "TMP_InputField", "TMP_Dropdown", "EventTrigger", "UnmaskRaycastFilter", "RaycastBlocker" };

        private static readonly string[] Interfaces =
        {
            "IPointerClickHandler", "IPointerDownHandler", "IPointerUpHandler", "IPointerEnterHandler", "IPointerExitHandler", "IPointerMoveHandler",
            "IInitializePotentialDragHandler", "IBeginDragHandler", "IDragHandler", "IEndDragHandler", "IDropHandler", "IScrollHandler", "ICanvasRaycastFilter",
        };

        public static bool IsReceiver(ComponentNode component) => Selectables.IsSelectable(component) || BuiltIn.Contains(component.TypeName) || component.Script?.IsKindOf(Interfaces) == true;
    }
}
