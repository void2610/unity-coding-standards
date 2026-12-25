using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 文字だけが違うボタンを、別の Prefab にしない。置いた側で文字を変えれば済む
    /// </summary>
    public sealed partial class TextOnlyVariantRule : AssetRule
    {
        public override string Id => "VUA6021";

        // 名前・文字・訳のキーと、Prefab Variant が根に必ず書く位置
        [GeneratedRegex(@"^(m_Name|m_text|m_Text|m_StringReference\..*|_entryId\..*|m_LocalPosition\..|m_LocalRotation\..|m_LocalEulerAnglesHint\..|m_AnchoredPosition\..|m_RootOrder)$")]
        private static partial Regex TextOnly();

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            // 根が入れ子の Prefab なら、このファイルは Prefab Variant
            if (!asset.IsPrefab || asset.Roots.FirstOrDefault() is not { IsNested: true } root || !root.Components.Any(Selectables.IsButton)) yield break;

            var nodes = asset.GameObjects.Concat<AssetNode>(asset.FindComponents()).ToList();
            if (nodes.TrueForAll(node => node.IsNested && node.DeclaredPaths.All(path => TextOnly().IsMatch(path))))
                yield return AssetDiagnostic.At(root, $"'{root.Name}' は元のボタンと文字しか違いません。Prefab を分けず、置いた側で文字を変えてください");
        }
    }
}
