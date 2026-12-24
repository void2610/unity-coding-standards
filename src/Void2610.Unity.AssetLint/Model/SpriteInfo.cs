namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 取り込んだスプライト
    /// </summary>
    /// <param name="Size">縦横のピクセル数</param>
    /// <param name="HasBorder">伸ばさずに残す枠線が決めてあるか</param>
    public readonly record struct SpriteInfo(Vector2 Size, bool HasBorder);
}
