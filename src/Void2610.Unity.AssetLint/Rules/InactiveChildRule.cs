using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 子を無効にしたまま保存しない。開いたときに見えず、消し忘れとも見分けがつかない。隠すのは実行時に C# で行う
    /// </summary>
    public sealed class InactiveChildRule : AssetRule
    {
        private const string IS_ACTIVE = "m_IsActive";

        public override string Id => "VUA6032";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var node in asset.GameObjects.Where(node => !node.IsRoot && !node.IsActive && node.Declares(IS_ACTIVE)))
                yield return AssetDiagnostic.At(node, $"'{node.Name}' が無効のまま保存されています。有効にして保存し、隠すのは実行時に行ってください", IS_ACTIVE);
        }
    }
}
