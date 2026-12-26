using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 解析 Real-ESRGAN 引擎回传文本里的进度百分比。
    /// </summary>
    public static class EngineProgress
    {
        private static readonly Regex PercentPattern =
            new Regex(@"(?<![\d.\-])(\d+(?:\.\d+)?)\s*%", RegexOptions.Compiled);

        /// <summary>
        /// 从引擎输出的一行中提取进度百分比（0-100 向下取整）。
        /// 找不到合法百分比时返回 false。
        /// </summary>
        public static bool TryParsePercent(string line, out int percent)
        {
            percent = 0;
            if (string.IsNullOrEmpty(line)) return false;

            var match = PercentPattern.Match(line);
            if (!match.Success) return false;

            double value;
            if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float,
                                 CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 100)
                return false;

            percent = (int)Math.Floor(value);
            return true;
        }
    }
}
