using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>每次引擎尝试独占一个暂存名。只有本次生成的非空结果才会发布。</summary>
    internal sealed class OutputFile : IDisposable
    {
        private static readonly Regex PreviousSuffix = new Regex(
            @"_x[234]_[0-9]{2}-[0-9]{2}-[0-9]{2}(?:_[0-9]+)?\.(?:jpe?g|png|webp)(?:\.png)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly string _stem;
        private readonly string _extension;
        internal string TemporaryPath { get; }

        internal OutputFile(string input, UpscaleOptions options, DateTime time)
        {
            string directory = Path.GetDirectoryName(input);
            // 仅剥离完整的引擎输出后缀（含透明图片追加的 .png），普通双扩展名保留原有主名。
            string file = Path.GetFileName(input);
            var previous = PreviousSuffix.Match(file);
            string name = previous.Success ? file.Substring(0, previous.Index) : Path.GetFileNameWithoutExtension(file);
            _stem = Path.Combine(directory, name + "_x" + options.Scale + "_" + time.ToString("HH-mm-ss", CultureInfo.InvariantCulture));
            _extension = "." + options.Extension;
            TemporaryPath = Path.Combine(directory, "~esr-" + Guid.NewGuid().ToString("N") + _extension);
        }

        internal string Publish()
        {
            // 输入含透明通道时，引擎可能在原始输出名后追加 .png。
            string extra = HasData(TemporaryPath) ? "" : ".png";
            string source = TemporaryPath + extra;
            if (!HasData(source)) throw new ProcessingException("NoOutput", _stem + _extension);

            for (int i = 1; ; i++)
            {
                string suffix = i == 1 ? "" : "_" + i.ToString(CultureInfo.InvariantCulture);
                string target = _stem + suffix + _extension + extra;
                try
                {
                    // Move 不允许覆盖，即使另一个实例在同一秒提交也不损坏已有文件。
                    File.Move(source, target);
                    return target;
                }
                catch (IOException) when (File.Exists(target) || Directory.Exists(target)) { }
            }
        }

        private static bool HasData(string path)
        {
            var file = new FileInfo(path);
            return file.Exists && file.Length > 0;
        }

        public void Dispose()
        {
            // 一条路径被占用时仍尝试清理另一条，不吞掉删除异常。
            try { File.Delete(TemporaryPath); }
            finally { File.Delete(TemporaryPath + ".png"); }
        }
    }
}
