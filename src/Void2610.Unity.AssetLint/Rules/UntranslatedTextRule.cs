using System.Text.RegularExpressions;
using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 画面に出る日本語に訳を付ける。C# が書き換える文字は、書き換える側で訳を引くので対象外。訳の表を持つゲームだけで見る
    /// </summary>
    public sealed partial class UntranslatedTextRule : AssetRule
    {
        // TextMesh Pro の文字と、uGUI に元からある文字
        private static readonly string[] Contents = { "m_text", "m_Text" };
        private const string LOCALIZE = "LocalizeStringEvent";
        private const string TABLE = "m_StringReference.m_TableReference.m_TableCollectionName";
        private const string KEY_ID = "m_StringReference.m_TableEntryReference.m_KeyId";
        private const string KEY = "m_StringReference.m_TableEntryReference.m_Key";

        public override string Id => "VUA6033";

        [GeneratedRegex(@"[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}]")]
        private static partial Regex JapanesePattern();

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (asset.Project.Tables.IsEmpty) yield break;

            foreach (var text in asset.FindComponents())
            {
                foreach (var field in Contents.Where(field => text.Declares(field) && JapanesePattern().IsMatch(text.Get(field) ?? "")))
                {
                    if (!text.IsWired && !IsTranslated(asset.Project, text.Owner)) yield return AssetDiagnostic.At(text, $"'{text.Owner.Name}' の「{text.Get(field)!.Split('\n')[0]}」に訳がありません。{LOCALIZE} を付けて、表のキーを選んでください", field);
                }
            }
            foreach (var localize in asset.FindComponents(LOCALIZE).Where(component => component.Declares(TABLE, KEY_ID, KEY)))
            {
                if (!IsBlank(localize) && !HasKey(asset.Project, localize)) yield return AssetDiagnostic.At(localize, $"'{localize.Owner.Name}' の訳のキーが、表にありません。{LOCALIZE} のキーを選び直してください", TABLE, KEY_ID, KEY);
            }
        }

        // 訳を引く部品を自分で作っているゲームでは、表のキーを名前で持つ部品が付いている
        private static bool IsTranslated(UnityProject project, GameObjectNode node)
        {
            return node.Find(LOCALIZE) is { } localize && HasKey(project, localize) || node.Components.Any(component => component.Script != null && component.Source.Paths.Any(path => project.Tables.ContainsName(component.Get(path))));
        }

        // 共通の文字の Prefab は、キーを空けておいて、置いた側で選ぶ
        private static bool IsBlank(ComponentNode localize) => localize.Get(KEY_ID) is null or "0" && string.IsNullOrEmpty(localize.Get(KEY));

        private static bool HasKey(UnityProject project, ComponentNode localize) => project.Tables.Contains(localize.Get(TABLE), localize.Get(KEY_ID), localize.Get(KEY));
    }
}
