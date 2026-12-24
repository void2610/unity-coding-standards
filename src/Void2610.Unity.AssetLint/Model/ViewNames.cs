namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// View の見分け方。型の名前で決める
    /// </summary>
    public static class ViewNames
    {
        private const string SUFFIX = "View";

        public static bool IsView(ComponentNode component) => component.TypeName.EndsWith(SUFFIX, StringComparison.Ordinal);
    }
}
