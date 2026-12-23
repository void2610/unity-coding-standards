using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 複製する見本を、使う側の Prefab に同居させない。見本を別の Prefab に分けると、差分がファイルごとに分かれ、見本を隠す処理も要らなくなる
    /// </summary>
    public sealed class TemplateInViewRule : AssetRule
    {
        public override string Id => "VUA6010";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var component in asset.FindComponents())
            {
                if (component.Script is not { } script) continue;

                foreach (var field in script.InstantiatedFields.Where(field => component.Declares(field) && component.GetReference(field) is { Guid: null }))
                    yield return AssetDiagnostic.At(component, $"{component.TypeName}.{field} が、同じファイルの中のオブジェクトを複製しています。見本を別の Prefab に分けてください", field);
            }
        }
    }
}
