using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 元の Prefab に無いものを指す上書きを残さない。元の Prefab を作り直すと、置いた側で決めた値が、知らせも無く効かなくなる
    /// </summary>
    public sealed class DanglingOverrideRule : AssetRule
    {
        public override string Id => "VUA6040";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var instance in asset.Instances)
            {
                if (asset.Project.FindPrefab(instance.SourceGuid) is not { } source) continue;

                var name = asset.GameObjects.FirstOrDefault(node => node.Instance == instance && node.IsInstanceRoot)?.Name ?? "";
                foreach (var id in instance.OverriddenIds.Where(id => !source.Contains(id)))
                {
                    var values = instance.OverridesOf(id);
                    yield return new AssetDiagnostic(values.Values.Min(value => value.Line), name, $"'{name}' の {values.Count} 個の上書き ({string.Join("、", values.Keys.Select(path => path.Split('.')[0]).Distinct().Take(3))}) が、{source.Path} にもう無いものを指しています。要る値は付け直し、要らなければ消してください");
                }
            }
        }
    }
}
