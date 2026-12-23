using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 文字のフォントは、プロジェクトで決めたものだけを使う。使ってよいフォントは .editorconfig の allowed_fonts に、拡張子を除いたファイル名で並べる
    /// </summary>
    public sealed class FontRule : AssetRule
    {
        private const string FONT = "m_fontAsset";

        public override string Id => "VUA6017";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            var allowed = options.GetNames("allowed_fonts");
            // この値を持つのは TextMesh Pro の文字だけ
            foreach (var text in asset.FindComponents().Where(component => component.Declares(FONT) && component.Get("m_fontSize") != null))
            {
                if (text.GetReference(FONT) is not { } font)
                {
                    yield return AssetDiagnostic.At(text, $"'{text.Owner.Name}' のフォントが空です", FONT);
                    continue;
                }
                var name = text.GetAssetName(FONT) ?? font.Guid;
                if (allowed.Count > 0 && !allowed.Contains(name)) yield return AssetDiagnostic.At(text, $"'{text.Owner.Name}' のフォントが '{name}' です。使ってよいのは {string.Join("・", allowed)} です", FONT);
            }
        }
    }
}
