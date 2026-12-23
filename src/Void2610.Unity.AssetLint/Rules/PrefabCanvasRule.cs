using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Prefab に Canvas を持たせない。描く順は、シーンにある 1 つの Canvas の中の並びで決める
    /// </summary>
    public sealed class PrefabCanvasRule : AssetRule
    {
        public override string Id => "VUA6004";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var node in asset.GameObjects)
            {
                if (node.Find(ComponentTypes.CANVAS) is not { } canvas) continue;

                yield return new AssetDiagnostic(canvas.Source.Line, node.Name, $"Prefab の '{node.Name}' に Canvas が付いています。シーンの Canvas の下に置き、前後は並び順で決めてください");
            }
        }
    }
}
