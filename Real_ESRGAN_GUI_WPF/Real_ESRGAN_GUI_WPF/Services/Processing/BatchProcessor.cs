using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>只负责编排一批文件。校验与引擎操作在后台执行，提示与进度回到调用方的同步上下文。</summary>
    internal sealed class BatchProcessor
    {
        private readonly Action _ensureComponents;
        private readonly IHardwareMemoryProbe _memory;
        private readonly IImageEngine _engine;

        internal BatchProcessor(Action ensureComponents, IHardwareMemoryProbe memory, IImageEngine engine)
        {
            _ensureComponents = ensureComponents;
            _memory = memory;
            _engine = engine;
        }

        internal async Task<bool> RunAsync(string[] files, UpscaleOptions options, IBatchView view, CancellationToken token)
        {
            if (files == null || files.Length == 0) return false;
            bool succeeded = true;
            for (int index = 0; index < files.Length; index++)
            {
                if (token.IsCancellationRequested) return false;
                try
                {
                    await Task.Run(_ensureComponents, token);
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested) await view.ShowErrorAsync(new ProcessingException("ComponentsMissing", ex.Message));
                    return false;
                }

                try
                {
                    await RunFileAsync(files[index], options, index, files.Length, view, token);
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested) return false;
                    succeeded = false;
                    await view.ShowErrorAsync(ex);
                }
                if (token.IsCancellationRequested) return false;
                view.SetProgress(OverallPercent(index, 100, files.Length));
            }
            return succeeded;
        }

        private async Task RunFileAsync(string file, UpscaleOptions options, int index, int total, IBatchView view, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (!IsSupported(file)) throw new ProcessingException("UnsupportedFile");
            string path = Path.GetFullPath(file);
            view.SelectInput(path, null);
            var capacity = await Task.Run(() => Validate(path, options.Factor), token);
            token.ThrowIfCancellationRequested();
            if (capacity != null) view.SelectInput(path, capacity);
            int gpu = capacity?.GpuDeviceIndex ?? -1;
            view.StartFile(path, index + 1, total);
            view.SetProgress(OverallPercent(index, 0, total));
            bool active = true;
            var progress = new Progress<int>(value =>
            {
                // 已经排队的回调可能在下一个文件启动后才执行。
                if (Volatile.Read(ref active) && !token.IsCancellationRequested)
                    view.SetProgress(OverallPercent(index, value, total));
            });
            try
            {
                await Task.Run(() => _engine.RunAsync(path, options, gpu, progress, token), token);
            }
            finally { Volatile.Write(ref active, false); }
        }

        internal static bool IsSupported(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return false;
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".jpg": case ".jpeg": case ".png": case ".webp": return true;
                default: return false;
            }
        }

        internal static int OverallPercent(int index, int percent, int total) => (int)((100L * index + percent) / total);

        private ImageCapacityEstimate Validate(string path, int scale)
        {
            if (!File.Exists(path)) throw new ProcessingException("InputMissing", path);
            // WIC 可能没有 WebP 解码器。此时仍由引擎校验输入，绝不沿用上一张图片的显卡索引。
            if (!ImageSizeGuard.TryGetPixelSize(path, out int width, out int height)) return null;
            var capacity = ImageCapacityEstimator.Estimate(_memory.Read());
            if (!capacity.HasUsableBudget) throw new ProcessingException("HardwareMemoryUnavailable", capacity.Diagnostic);
            if (ImageSizeGuard.ExceedsOutputLimit(width, height, scale, capacity.MaxOutputPixels,
                                                 out long outputWidth, out long outputHeight))
            {
                throw new ProcessingException("ImageTooLarge", width, height, scale, outputWidth, outputHeight,
                    ((decimal)outputWidth * outputHeight / 1000000m).ToString("0.#"),
                    (capacity.MaxOutputPixels / 1000000m).ToString("0.#"));
            }
            return capacity;
        }
    }
}
