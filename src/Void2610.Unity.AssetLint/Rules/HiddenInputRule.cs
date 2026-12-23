using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 透明で保存する CanvasGroup は、入力も切っておく。見えないのに押せると、後ろの部品が反応しなくなる
    /// </summary>
    public sealed class HiddenInputRule : AssetRule
    {
        private const string ALPHA = "m_Alpha";
        private const string INTERACTABLE = "m_Interactable";
        private const string BLOCKS_RAYCASTS = "m_BlocksRaycasts";

        public override string Id => "VUA6013";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var group in asset.FindComponents("CanvasGroup"))
            {
                if (!group.Declares(ALPHA, INTERACTABLE, BLOCKS_RAYCASTS) || group.GetFloat(ALPHA) != 0f) continue;
                if (group.Get(INTERACTABLE) != "1" && group.Get(BLOCKS_RAYCASTS) != "1") continue;

                yield return AssetDiagnostic.At(group, $"'{group.Owner.Name}' は透明なのに入力を受けます。Interactable と Blocks Raycasts も切ってください", ALPHA, INTERACTABLE, BLOCKS_RAYCASTS);
            }
        }
    }
}
