using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Prefab とシーンのルール 1 つ。継承したクラスを置けば自動で見つけて実行する。重大度と例外は .editorconfig で決まるので、ルールの側では見ない
    /// </summary>
    public abstract class AssetRule
    {
        public abstract string Id { get; }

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
