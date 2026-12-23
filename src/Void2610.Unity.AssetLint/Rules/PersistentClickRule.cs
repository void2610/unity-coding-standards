using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// ボタンのクリックをインスペクタで配線しない。C# で購読していれば、呼び出し元を検索で見つけられる
    /// </summary>
    public sealed class PersistentClickRule : AssetRule
    {
        private const string CALLS = "m_OnClick.m_PersistentCalls.m_Calls.Array.size";

        public override string Id => "VUA6023";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var button in asset.FindComponents().Where(component => component.Declares(CALLS) && component.GetFloat(CALLS) > 0f))
                yield return AssetDiagnostic.At(button, $"'{button.Owner.Name}' のクリックがインスペクタで配線されています。C# で OnClickAsObservable を購読してください", CALLS);
        }
    }
}
