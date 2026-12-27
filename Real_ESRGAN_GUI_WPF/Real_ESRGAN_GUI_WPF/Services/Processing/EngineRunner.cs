using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF
{
    internal interface IImageEngine
    {
        Task RunAsync(string input, UpscaleOptions options, int gpu, IProgress<int> progress, CancellationToken token);
    }

    /// <summary>进程、输出和取消注册只属于当前尝试，不在窗口或全局变量中保存进程引用。</summary>
    internal sealed class EngineRunner : IImageEngine
    {
        private readonly string _executable;
        private readonly Func<ProcessStartInfo, bool> _restrictDrivers;

        internal EngineRunner(string executable, Func<ProcessStartInfo, bool> restrictDrivers)
        {
            _executable = executable;
            _restrictDrivers = restrictDrivers;
        }

        public async Task RunAsync(string input, UpscaleOptions options, int gpu, IProgress<int> progress, CancellationToken token)
        {
            var start = new ProcessStartInfo(_executable)
            {
                WorkingDirectory = Path.GetDirectoryName(_executable),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };
            VulkanGuard.Apply(start);
            // 内嵌引擎的普通 Vulkan 路径在 2×/3× 处理四通道图片时可能输出全透明或错色。
            // TTA 开销较大，只为受影响的输入启用；同一文件重试时沿用该选择。
            token.ThrowIfCancellationRequested();
            bool useTta = options.Model == UpscaleOptions.VideoModel && options.Factor < 4 &&
                          ImageSizeGuard.MayHaveAlpha(input);
            for (int attempt = 0; ; attempt++)
            {
                token.ThrowIfCancellationRequested();
                using (var output = new OutputFile(input, options, DateTime.Now))
                {
                    start.Arguments = $"-i \"{input}\" -o \"{output.TemporaryPath}\" -n {options.Model} -s {options.Scale}";
                    if (gpu >= 0) start.Arguments += " -g " + gpu.ToString(CultureInfo.InvariantCulture);
                    if (useTta) start.Arguments += " -x";

                    var error = new EngineLog();
                    var standard = new EngineLog();
                    int code = await ExecuteAsync(start, error, standard, progress, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (code == 0)
                    {
                        output.Publish();
                        return;
                    }

                    if (attempt == 0 && (error.DeviceFailure || standard.DeviceFailure) && _restrictDrivers(start))
                    {
                        // 过滤 ICD 后设备会重新编号，不能沿用第一次的物理设备索引。
                        gpu = -1;
                        progress.Report(0);
                        continue;
                    }
                    if (code == unchecked((int)0xC0000005)) throw new ProcessingException("EngineCrashed", code);
                    string detail = error.ToString();
                    throw new ProcessingException("EngineFailed", code, string.IsNullOrWhiteSpace(detail) ? standard.ToString() : detail);
                }
            }
        }

        private static async Task<int> ExecuteAsync(ProcessStartInfo start, EngineLog error, EngineLog standard,
                                                     IProgress<int> progress, CancellationToken token)
        {
            using (var process = Process.Start(start))
            {
                if (process == null) throw new InvalidOperationException(start.FileName);
                if (!EngineJob.Assign(process)) Trace.TraceWarning("Engine Job unavailable; relying on cancellation.");
                using (token.Register(() => Stop(process)))
                {
                    // 两个管道必须同时排空；取消后也等句柄释放再清理临时输出。
                    var stderr = error.ReadAsync(process.StandardError, progress);
                    var stdout = standard.ReadAsync(process.StandardOutput, null);
                    await Task.WhenAll(stderr, stdout, Task.Run(() => process.WaitForExit())).ConfigureAwait(false);
                    return process.ExitCode;
                }
            }
        }

        private static void Stop(Process process)
        {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { /* 进程恰好自行退出。 */ }
            catch (Win32Exception ex) { Trace.TraceWarning(ex.Message); }
        }
    }

    /// <summary>只保存诊断首尾；即使进度输出很长，也逐行检查设备错误。</summary>
    internal sealed class EngineLog
    {
        private const int Limit = 1200;
        private readonly StringBuilder _text = new StringBuilder();
        private bool _truncated;
        internal bool DeviceFailure { get; private set; }

        internal async Task ReadAsync(StreamReader stream, IProgress<int> progress)
        {
            string line;
            int last = -1;
            while ((line = await stream.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                DeviceFailure |= line.IndexOf("invalid gpu device", StringComparison.OrdinalIgnoreCase) >= 0
                    || line.IndexOf("vkEnumeratePhysicalDevices failed", StringComparison.OrdinalIgnoreCase) >= 0;
                _text.AppendLine(line);
                if (_text.Length > Limit)
                {
                    _text.Remove(Limit / 2, _text.Length - Limit);
                    _truncated = true;
                }
                if (progress != null && EngineProgress.TryParsePercent(line, out int value) && value != last)
                {
                    progress.Report(value);
                    last = value;
                }
            }
        }

        public override string ToString()
        {
            string text = _text.ToString();
            return _truncated ? text.Insert(Limit / 2, "\r\n...\r\n") : text;
        }
    }
}
