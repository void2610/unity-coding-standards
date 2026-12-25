namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// Image の描き方の見分け方
    /// </summary>
    public static class Images
    {
        private const string SIMPLE = "0";
        private const string SLICED = "1";
        private const string FILLED = "3";

        /// <summary>枠の大きさに合わせて、絵の全体を伸び縮みさせるか。Sliced も、枠線の無い画像なら同じ。Tiled は並べるだけなので伸ばさない</summary>
        public static bool FollowsFrame(ComponentNode image, SpriteInfo sprite) => image.Get("m_Type") switch
        {
            SIMPLE or FILLED => true,
            SLICED => !sprite.HasBorder,
            _ => false,
        };

        /// <summary>枠の中で、絵の縦横比を保つ設定か</summary>
        public static bool PreservesAspect(ComponentNode image) => image.Get("m_PreserveAspect") == "1";
    }
}
