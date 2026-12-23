using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 選んでも見た目が変わらない部品を置かない。パッドでは、いまどこを選んでいるかが見た目でしか分からない
    /// </summary>
    public sealed class SelectionFeedbackRule : AssetRule
    {
        private const string MODE = "m_Navigation.m_Mode";
        private const string TRANSITION = "m_Transition";
        private const string NONE = "0";
        private const string COLOR_TINT = "1";

        // 選択を受け取るインターフェース。実装した部品が付いていれば、C# の側で見た目を変えているとみなす
        private static readonly string[] SelectHandlers = { "ISelectHandler", "IPointerEnterHandler" };
        private static readonly string[] Channels = { "r", "g", "b", "a" };

        public override string Id => "VUA6028";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var selectable in asset.FindComponents().Where(component => component.Declares(TRANSITION, MODE, "m_Colors")))
            {
                // Navigation が None なら、パッドでは選ばれない
                if (selectable.Get(MODE) is null or NONE || ChangesLook(selectable)) continue;
                if (selectable.Owner.Components.Any(component => component != selectable && component.TypeName != "SelectableSe" && component.Script?.Implements(SelectHandlers) == true)) continue;

                yield return AssetDiagnostic.At(selectable, $"'{selectable.Owner.Name}' は選んでも見た目が変わりません。SelectableTween などを付けるか、選ばせない部品なら Navigation を None にしてください", TRANSITION, MODE);
            }
        }

        private static bool ChangesLook(ComponentNode selectable) => selectable.Get(TRANSITION) switch
        {
            NONE => false,
            COLOR_TINT => Channels.Any(channel => selectable.GetFloat("m_Colors.m_SelectedColor." + channel) != selectable.GetFloat("m_Colors.m_NormalColor." + channel)),
            _ => true,
        };
    }
}
