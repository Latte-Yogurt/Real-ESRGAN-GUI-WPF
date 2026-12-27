using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 启动引擎前读取图片尺寸，并按当前机器可用显存/可用内存动态计算的上界做判断。
    /// </summary>
    internal static class ImageSizeGuard
    {
        internal static bool TryGetPixelSize(string filePath, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrEmpty(filePath)) return false;

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var decoder = BitmapDecoder.Create(
                        stream,
                        BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile,
                        BitmapCacheOption.None);
                    if (decoder.Frames.Count == 0) return false;

                    var frame = decoder.Frames[0];
                    if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0) return false;

                    width = frame.PixelWidth;
                    height = frame.PixelHeight;
                    return true;
                }
            }
            catch (Exception ex) when (IsHeaderError(ex))
            {
                // 无法读取尺寸时不阻断正常流程，交由引擎自己的输入校验处理
                return false;
            }
        }

        private static bool IsHeaderError(Exception ex) => ex is IOException || ex is NotSupportedException ||
            ex is FileFormatException || ex is UnauthorizedAccessException || ex is ArgumentException ||
            ex is System.Runtime.InteropServices.COMException;

        // 判断通道布局而不是查找透明像素：不透明的 RGBA 图也会触发引擎问题。
        internal static bool MayHaveAlpha(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    // 引擎按内容解码。只对 JPEG 文件头走快速路径，不能仅凭扩展名排除透明通道。
                    int first = stream.ReadByte();
                    if (first == 0xff && stream.ReadByte() == 0xd8) return false;
                    stream.Position = 0;
                    if (first == 'R') return WebPHasAlpha(stream); // 进一步校验 RIFF 和 WEBP 标记。
                    var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat |
                        BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                    return frame.Format.Masks.Count == 4 || frame.Palette?.Colors.Any(c => c.A != 255) == true;
                }
            }
            catch (Exception ex) when (IsHeaderError(ex))
            {
                // 无法确认时优先避免错图；输入是否合法仍由引擎判断。
                return true;
            }
        }

        // WIC 可能缺少 WebP 解码器，或统一把 RGB 和 RGBA 报为 32 位。只读取首块标志。
        private static bool WebPHasAlpha(Stream stream)
        {
            var header = new byte[25];
            if (stream.Read(header, 0, header.Length) != header.Length) return true;
            var ascii = System.Text.Encoding.ASCII;
            if (ascii.GetString(header, 0, 4) != "RIFF" || ascii.GetString(header, 8, 4) != "WEBP") return true;
            switch (ascii.GetString(header, 12, 4))
            {
                case "VP8 ": return false;
                case "VP8X": return (header[20] & 0x10) != 0; // 扩展头的 Alpha 标志
                case "VP8L": return header[20] != 0x2f || (header[24] & 0x10) != 0; // 无损头 alpha_is_used
                default: return true;
            }
        }

        /// <summary>
        /// 返回 true 表示预计输出像素数超过本次硬件动态上界；maxOutputPixels 为本次计算出的上界。
        /// </summary>
        internal static bool ExceedsOutputLimit(int width, int height, int scale,
                                                long maxOutputPixels,
                                                out long outputWidth, out long outputHeight)
        {
            outputWidth = (long)width * scale;
            outputHeight = (long)height * scale;
            if (width <= 0 || height <= 0 || scale <= 0 || maxOutputPixels <= 0) return false;

            // 正整数相除向下取整；先除后比，避免极端输入下输出面积乘法溢出。
            return outputWidth > maxOutputPixels / outputHeight;
        }
    }
}
