using System;
using System.IO;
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
            catch
            {
                // 无法读取尺寸时不阻断正常流程，交由引擎自己的输入校验处理
                return false;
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

            decimal outputPixels = (decimal)outputWidth * outputHeight;
            return outputPixels > maxOutputPixels;
        }
    }
}
