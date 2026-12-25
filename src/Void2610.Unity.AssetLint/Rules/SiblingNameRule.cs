using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 兄弟に同じ名前を付けない。E2E は UI を名前の道筋で指すので、同じ名前が並ぶと片方にしか届かない
    /// </summary>
    public sealed class SiblingNameRule : AssetRule
    {
        private const string NAME = "m_Name";

        public override string Id => "VUA6038";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var same in asset.GameObjects.Where(node => node.Parent != null).GroupBy(node => (node.Parent, node.Name)).Where(group => group.Count() > 1))
            {
                // このファイルで名前を付けたものが無ければ、直す相手は元の Prefab
                if (same.FirstOrDefault(node => node.Declares(NAME)) is { } node) yield return AssetDiagnostic.At(node, $"'{node.Parent!.Name}' の下に、'{node.Name}' が {same.Count()} つあります。役割の分かる別の名前にしてください");
            }
        }
    }
}
