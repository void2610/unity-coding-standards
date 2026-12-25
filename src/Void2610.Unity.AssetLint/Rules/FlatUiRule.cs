using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// UI の奥行き (z) は 0 にする。カメラで描く Canvas では、描く範囲から外れて消える原因になる
    /// </summary>
    public sealed class FlatUiRule : AssetRule
    {
        private const string Z = "m_LocalPosition.z";

        public override string Id => "VUA6022";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var rect in asset.FindComponents(ComponentTypes.RECT_TRANSFORM).Where(rect => rect.Introduces(Z) && rect.GetFloat(Z) is { } z && z != 0f))
                yield return AssetDiagnostic.At(rect, $"'{rect.Owner.Name}' の奥行き (z) が {rect.GetFloat(Z)} です。0 にし、前後は並び順で決めてください", Z);
        }
    }
}
