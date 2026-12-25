using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// シーンに UI を直接組まず、Prefab にして置く。シーンの差分が小さくなり、単体で開いて直せる
    /// </summary>
    public sealed class SceneUiPrefabRule : AssetRule
    {
        private static readonly string[] Parts = ComponentTypes.Texts.Concat(new[] { "Image", "RawImage", "Button" }).ToArray();

        public override string Id => "VUA6014";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (asset.IsPrefab) yield break;

            foreach (var node in asset.GameObjects.Where(node => node is { IsNested: false, Parent: not null } && node.Has(Parts)))
                yield return AssetDiagnostic.At(node, $"'{node.Name}' がシーンに直接組まれています。Prefab にして置いてください");
        }
    }
}
