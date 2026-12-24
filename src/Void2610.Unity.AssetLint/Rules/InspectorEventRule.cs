using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ボタンのクリックなどのイベントをインスペクタで配線しない。C# で購読していれば、呼び出し元を検索で見つけられる
    /// </summary>
    public sealed class InspectorEventRule : AssetRule
    {
        private const string CALLS = "m_PersistentCalls.m_Calls.Array.size";
        // 訳を文字へ入れる配線は、Unity が部品を足したときに自動で作る
        private const string LOCALIZE = "LocalizeStringEvent";

        public override string Id => "VUA6023";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var component in asset.FindComponents().Where(component => component.TypeName != LOCALIZE))
            {
                foreach (var path in component.DeclaredPaths.Where(path => path.EndsWith(CALLS, StringComparison.Ordinal) && component.GetFloat(path) > 0f))
                    yield return AssetDiagnostic.At(component, $"'{component.Owner.Name}' の {component.TypeName} のイベント ({path.Split('.')[0]}) がインスペクタで配線されています。C# で購読してください", path);
            }
        }
    }
}
