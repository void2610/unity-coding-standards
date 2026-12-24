namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// Canvas の見分け方
    /// </summary>
    public static class Canvases
    {
        private const string WORLD_SPACE = "2";

        /// <summary>画面に描く、いちばん外の Canvas か。世界に置く Canvas は含まない。親も UI なら、Canvas の中に置いた Canvas なので外ではない</summary>
        public static bool IsScreenRoot(ComponentNode canvas) => canvas.Get("m_RenderMode") != WORLD_SPACE && canvas.Owner.Parent?.Has(ComponentTypes.RECT_TRANSFORM) != true;
    }
}
