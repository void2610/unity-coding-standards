using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Prefab かシーンを 1 つずつ調べるルール
    /// </summary>
    public abstract class AssetRule : LintRule
    {
        public abstract IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options);
    }

    /// <summary>
    /// 見つけた違反 1 つ
    /// </summary>
    /// <param name="ObjectName">違反しているオブジェクトの名前。例外の指定に使う</param>
    public sealed record AssetDiagnostic(int Line, string ObjectName, string Message)
    {
        /// <summary>部品の違反。値の違反なら、その値を渡して決めている行を指す</summary>
        public static AssetDiagnostic At(ComponentNode component, string message, params string[] propertyPaths) => new(component.LineOf(propertyPaths), component.Owner.Name, message);

        /// <summary>GameObject の違反</summary>
        public static AssetDiagnostic At(GameObjectNode node, string message, string propertyPath = "m_Name") => new(node.LineOf(propertyPath), node.Name, message);
    }
}
