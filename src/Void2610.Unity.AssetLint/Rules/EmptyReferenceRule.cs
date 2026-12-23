using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// [SerializeField] の参照を空のまま残さない。C# の側は配線されている前提で書くので、空だと実行時に落ちる。空でよいフィールドは、C# で [CanBeNull] を付けて示す
    /// </summary>
    public sealed class EmptyReferenceRule : AssetRule
    {
        public override string Id => "VUA6009";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var component in asset.FindComponents())
            {
                if (component.Script is not { } script) continue;

                foreach (var field in script.SerializedFields.Except(script.OptionalFields).Where(field => component.Declares(field)))
                {
                    var paths = component.Get(field + ".Array.size") is { } size && int.TryParse(size, out var count) ? Enumerable.Range(0, count).Select(i => $"{field}.Array.data[{i}]") : new[] { field };
                    // シーンの物を指す参照は Prefab に入れられないので、置いた側で入れてあればよい
                    foreach (var path in paths.Where(path => component.Get(path + ".fileID") == "0" && !component.IsWiredWherePlaced(path)))
                        yield return AssetDiagnostic.At(component, $"'{component.Owner.Name}' の {component.TypeName}.{path.Replace(".Array.data", "")} が空です。参照を入れるか、空でよければ C# の側に [CanBeNull] を付けてください", path);
                }
            }
        }
    }
}
