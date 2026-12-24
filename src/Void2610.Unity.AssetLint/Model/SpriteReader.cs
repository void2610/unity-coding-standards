using System.Globalization;
using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 画像と、その .meta に書かれた取り込みの設定から、スプライトを読む
    /// </summary>
    internal static partial class SpriteReader
    {
        private const string NO_BORDER = "{x: 0, y: 0, z: 0, w: 0}";

        // 1 枚の画像として取り込んだときの枠線
        [GeneratedRegex(@"\n  spriteBorder: (?<border>\{.*?\})")]
        private static partial Regex SingleBorderPattern();

        // 分けた画像 1 枚の範囲・枠線と、参照に使う ID
        [GeneratedRegex(@"    rect:\s+serializedVersion: 2\s+x: \S+\s+y: \S+\s+width: (?<width>\S+)\s+height: (?<height>\S+)(?:(?!\n    - ).)*?\n      border: (?<border>\{.*?\})(?:(?!\n    - ).)*?\n      internalID: (?<id>-?\d+)", RegexOptions.Singleline)]
        private static partial Regex SlicePattern();

        /// <summary>画像の中の、その ID のスプライト。読めない形式なら null</summary>
        public static SpriteInfo? Read(string imagePath, long fileId)
        {
            var meta = File.ReadAllText(imagePath + ".meta");
            // 1 枚の画像として取り込んでいれば、.meta に分けた範囲が残っていても使われない
            if (meta.Contains("\n  spriteMode: 1\n")) return ImageSizeReader.Read(imagePath) is { } size ? new SpriteInfo(size, HasBorder(SingleBorderPattern().Match(meta))) : null;

            var slice = SlicePattern().Matches(meta).FirstOrDefault(match => match.Groups["id"].Value == fileId.ToString(CultureInfo.InvariantCulture));
            return slice != null ? new SpriteInfo(new Vector2(ReadFloat(slice, "width"), ReadFloat(slice, "height")), HasBorder(slice)) : null;
        }

        private static float ReadFloat(Match match, string name) => float.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture);

        private static bool HasBorder(Match match) => match.Success && match.Groups["border"].Value != NO_BORDER;
    }
}
