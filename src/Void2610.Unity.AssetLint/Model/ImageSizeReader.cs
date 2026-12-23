using System.Buffers.Binary;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 画像ファイルの先頭から、縦横の大きさを読む
    /// </summary>
    internal static class ImageSizeReader
    {
        private const int HEADER_LENGTH = 26;

        /// <summary>縦横のピクセル数。読める形式でなければ null</summary>
        public static Vector2? Read(string path)
        {
            using var file = File.OpenRead(path);
            var header = new byte[HEADER_LENGTH];
            if (file.Read(header, 0, HEADER_LENGTH) < HEADER_LENGTH) return null;
            // PNG は横・縦、PSD は縦・横の順に書かれている
            if (header.AsSpan(1, 3).SequenceEqual("PNG"u8)) return new Vector2(ReadInt32(header, 16), ReadInt32(header, 20));
            if (header.AsSpan(0, 4).SequenceEqual("8BPS"u8)) return new Vector2(ReadInt32(header, 18), ReadInt32(header, 14));

            return header[0] == 0xFF && header[1] == 0xD8 ? ReadJpeg(file) : null;
        }

        private static int ReadInt32(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset));

        // JPEG は区切りをたどり、大きさの書かれた区切り (SOF) まで進む
        private static Vector2? ReadJpeg(FileStream file)
        {
            file.Position = 2;
            var segment = new byte[9];
            while (file.Read(segment, 0, 4) == 4)
            {
                var length = BinaryPrimitives.ReadUInt16BigEndian(segment.AsSpan(2));
                var isFrame = segment[1] is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);
                if (!isFrame)
                {
                    file.Position += length - 2;
                    continue;
                }
                return file.Read(segment, 4, 5) == 5 ? new Vector2(BinaryPrimitives.ReadUInt16BigEndian(segment.AsSpan(7)), BinaryPrimitives.ReadUInt16BigEndian(segment.AsSpan(5))) : null;
            }
            return null;
        }
    }
}
