namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 位置・大きさ・割合に使う 2 つの値の組
    /// </summary>
    public readonly record struct Vector2(float X, float Y)
    {
        public static readonly Vector2 Center = new(0.5f, 0.5f);
        public static readonly Vector2 One = new(1f, 1f);

        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);

        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.X - b.X, a.Y - b.Y);

        public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.X * b.X, a.Y * b.Y);

        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
