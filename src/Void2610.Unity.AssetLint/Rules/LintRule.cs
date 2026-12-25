namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ルール 1 つ。継承したクラスを置けば自動で見つけて実行する。重大度と例外は .editorconfig で決まるので、ルールの側では見ない
    /// </summary>
    public abstract class LintRule
    {
        public abstract string Id { get; }
    }
}
