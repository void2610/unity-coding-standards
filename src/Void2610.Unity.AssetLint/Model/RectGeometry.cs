namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// RectTransform の、ファイルの根から見た範囲
    /// </summary>
    public static class RectGeometry
    {
        /// <summary>Canvas の基準の大きさ。画面が 16:9 なら、いつもこの大きさになる</summary>
        public static readonly Vector2 Screen = new(1920f, 1080f);

        /// <summary>基準の大きさの画面での範囲。並べる部品が実行時に決めるもの、回っているもの、その中のものは分からないので null</summary>
        public static Rect? Of(ComponentNode rect) => Of(rect, Screen);

        /// <summary>Canvas がその大きさになったときの範囲</summary>
        public static Rect? Of(ComponentNode rect, Vector2 canvas) => Measure(rect, canvas)?.ToRect();

        /// <summary>画面いっぱいの大きさか</summary>
        public static bool FillsScreen(GameObjectNode node) => node.Find(ComponentTypes.RECT_TRANSFORM) is { } rect && Of(rect) is { } range && range.Size.X >= Screen.X && range.Size.Y >= Screen.Y;

        private static Frame? Measure(ComponentNode rect, Vector2 canvas)
        {
            if (rect.GetVector2("m_AnchorMin") is not { } min || rect.GetVector2("m_AnchorMax") is not { } max || rect.GetVector2("m_SizeDelta") is not { } delta
                || rect.GetVector2("m_AnchoredPosition") is not { } position || rect.GetVector2("m_Pivot") is not { } pivot || rect.GetVector2("m_LocalScale") is not { } scale) return null;

            // いちばん外の Canvas の大きさは Unity が描く先から決め、ファイルには書かない
            if (rect.Owner.Find(ComponentTypes.CANVAS) is { } root && Canvases.IsScreenRoot(root)) return new Frame(default, Vector2.One, canvas);
            if (rect.Owner.Parent?.Find(ComponentTypes.RECT_TRANSFORM) is not { } parentRect) return new Frame(default, Vector2.One, (max - min) * canvas + delta);
            if (LayoutDriver.IsDriven(rect) || IsRotated(rect) || Measure(parentRect, canvas) is not { } parent) return null;

            var size = (max - min) * parent.Size + delta;
            // 親の中心から見た、ピボットの位置と中心の位置
            var pivotPosition = (min + (max - min) * pivot - Vector2.Center) * parent.Size + position;
            var center = pivotPosition + (Vector2.Center - pivot) * size * scale;
            return new Frame(parent.Center + center * parent.Scale, parent.Scale * scale, size);
        }

        private static bool IsRotated(ComponentNode rect) => Math.Abs(rect.GetFloat("m_LocalRotation.z") ?? 0f) > 0.001f;

        // 中心は根から見た位置、大きさは倍率を掛ける前の値
        private readonly record struct Frame(Vector2 Center, Vector2 Scale, Vector2 Size)
        {
            // 縮みきって裏返った枠には、何も描かれない
            public Rect ToRect() => new(Center, new Vector2(Math.Max(Size.X, 0f) * Math.Abs(Scale.X), Math.Max(Size.Y, 0f) * Math.Abs(Scale.Y)));
        }
    }

    /// <summary>中心と大きさで表した範囲</summary>
    public readonly record struct Rect(Vector2 Center, Vector2 Size)
    {
        public float Area => Size.X * Size.Y;
        private float Left => Center.X - Size.X / 2f;
        private float Right => Center.X + Size.X / 2f;
        private float Bottom => Center.Y - Size.Y / 2f;
        private float Top => Center.Y + Size.Y / 2f;

        /// <summary>重なっている部分。重ならなければ null</summary>
        public Rect? Intersect(Rect other)
        {
            var (left, right) = (Math.Max(Left, other.Left), Math.Min(Right, other.Right));
            var (bottom, top) = (Math.Max(Bottom, other.Bottom), Math.Min(Top, other.Top));
            return right > left && top > bottom ? new Rect(new Vector2((left + right) / 2f, (bottom + top) / 2f), new Vector2(right - left, top - bottom)) : null;
        }

        /// <summary>枠からいちばん大きくはみ出している長さ。収まっていれば 0 以下</summary>
        public float OverflowFrom(Rect frame) => Math.Max(Math.Max(frame.Left - Left, Right - frame.Right), Math.Max(frame.Bottom - Bottom, Top - frame.Top));
    }
}
