using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 無くなった画像を指したままにしない。画像を入れ直して参照が切れると、画面に白い四角が出る
    /// </summary>
    public sealed class MissingImageRule : AssetRule
    {
        private static readonly string[] Fields = { "m_Sprite", "m_Texture" };

        public override string Id => "VUA6034";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            foreach (var component in asset.FindComponents("Image", "RawImage", "SpriteRenderer"))
            {
                foreach (var field in Fields.Where(field => component.Declares(field) && component.GetReference(field) is { } image && asset.Project.IsMissing(image)))
                    yield return AssetDiagnostic.At(component, $"'{component.Owner.Name}' の画像が、もう無いファイルを指しています。画像を入れ直すか、空にしてください", field);
            }
        }
    }
}
