using System.Globalization;
using System.Text.RegularExpressions;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>从引擎输出中提取第一个合法百分比，精确向下取整。</summary>
    public static class EngineProgress
    {
        private static readonly Regex PercentPattern = new Regex(
            @"(?<![\d.\-])([0-9]+)(?:\.([0-9]+))?\s*%", RegexOptions.Compiled);

        public static bool TryParsePercent(string line, out int percent)
        {
            percent = 0;
            if (string.IsNullOrEmpty(line)) return false;
            foreach (Match match in PercentPattern.Matches(line))
            {
                // 直接取整数部分，避免非常接近 100 的小数经浮点转换后提前显示完成。
                if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                    || value > 100 || (value == 100 && match.Groups[2].Value.Trim('0').Length != 0)) continue;
                percent = value;
                return true;
            }
            return false;
        }
    }
}
