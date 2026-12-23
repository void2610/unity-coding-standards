using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// Unity が付けた名前のままにしない。E2E は UI を名前の道筋で指すので、役割の分かる名前にする
    /// </summary>
    public sealed partial class DefaultNameRule : AssetRule
    {
        private const string NAME = "m_Name";

        public override string Id => "VUA6019";

        [GeneratedRegex(@"^(GameObject|Canvas|Image|RawImage|Text|Text \(TMP\)|Button|Panel|Slider|Toggle|Dropdown|InputField|Scroll View|New Sprite|Square|Circle)$|\(\d+\)$")]
        private static partial Regex DefaultName();

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // 根の名前は、Prefab ならファイル名と同じで、シーンの Canvas は 1 つだけなので、どちらも区別がつく
            foreach (var node in asset.GameObjects.Where(node => node.Declares(NAME) && !node.IsRoot && DefaultName().IsMatch(node.Name)))
                yield return AssetDiagnostic.At(node, $"'{node.Name}' は Unity が付けた名前です。役割の分かる名前にしてください");
        }
    }
}
