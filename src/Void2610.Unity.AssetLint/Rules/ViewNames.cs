using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// View を名前で見分ける
    /// </summary>
    internal static class ViewNames
    {
        private const string SUFFIX = "View";

        public static bool IsView(ComponentNode component) => component.TypeName.EndsWith(SUFFIX, StringComparison.Ordinal);
    }
}
