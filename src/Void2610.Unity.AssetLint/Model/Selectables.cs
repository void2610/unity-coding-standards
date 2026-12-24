namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// Button・Toggle・Slider など、選べる部品の見分け方。Unity の Selectable を継承した部品は、どれも Navigation の設定を持つ
    /// </summary>
    public static class Selectables
    {
        public const string NAVIGATION = "m_Navigation.m_Mode";
        public const string TRANSITION = "m_Transition";

        private const string NONE = "0";
        private const string BUTTON = "Button";

        public static bool IsSelectable(ComponentNode component) => component.Get(NAVIGATION) != null;

        /// <summary>パッドで選べるか。Navigation が None なら、マウスでしか押せない</summary>
        public static bool CanBeSelected(ComponentNode component) => component.Get(NAVIGATION) is not (null or NONE);

        /// <summary>Button か、それを継承した部品か</summary>
        public static bool IsButton(ComponentNode component) => component.TypeName == BUTTON || component.Script?.IsKindOf(BUTTON) == true;
    }
}
