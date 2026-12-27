using Real_ESRGAN_GUI_WPF.Services;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>只有文件通过校验才切换窗口。进度窗、取消订阅和错误提示的生命周期属于同一批次。</summary>
    internal sealed class BatchView : IBatchPresentation
    {
        private readonly MainWindow _owner;
        private readonly CancellationTokenSource _cancellation;
        private ProcessWindow _progress;
        private bool _restoreOwner;

        internal BatchView(MainWindow owner, CancellationTokenSource cancellation)
        {
            _owner = owner;
            _cancellation = cancellation;
        }

        // 兼容公开的只读观察场景。批处理和引擎从不反向读取此快照。
        public void SelectInput(string path, ImageCapacityEstimate capacity)
        {
            Parameters.FilePath = path;
            Parameters.FileName = Path.GetFileNameWithoutExtension(path);
            Parameters.DirectoryPath = Path.GetDirectoryName(path);
            Parameters.SelectedGpuIndex = capacity?.GpuDeviceIndex ?? -1;
            Parameters.OutputPixelLimit = capacity?.MaxOutputPixels ?? 0;
        }

        public void StartFile(string path, int number, int total)
        {
            if (_progress == null)
            {
                _progress = new ProcessWindow();
                _progress.CancelRequested += Cancel;
                _restoreOwner = _owner.IsVisible;
                if (_restoreOwner) _owner.Hide();
                _progress.Show();
            }
            _progress.SetStatus(string.Format(Localization.Get("ProcessFileStatus"), number, total, Path.GetFileName(path)));
        }

        private void Cancel(object sender, EventArgs e)
        {
            _progress.SetStatus(Localization.Get("ProcessCancelling"));
            _cancellation.Cancel();
        }

        public void SetProgress(int percent) => _progress?.SetProgress(percent);

        internal static string Describe(Exception error)
        {
            if (error is ProcessingException failure)
            {
                string template = Localization.Get(failure.Message);
                if (failure.Message == "ComponentsMissing") template += Environment.NewLine + "{0}";
                return string.Format(template, failure.Arguments);
            }
            return string.Format(Localization.Get("GenericError"), error.Message);
        }

        public async Task ShowErrorAsync(Exception error)
        {
            if (_cancellation.IsCancellationRequested) return;
            bool restore = _progress?.IsVisible == true;
            if (restore) _progress.Hide();
            try { await MessageService.ShowErrorAsync(Describe(error)); }
            finally
            {
                if (restore && !_cancellation.IsCancellationRequested) _progress?.Show();
            }
        }

        public void Dispose()
        {
            if (_progress == null) return;
            _progress.CancelRequested -= Cancel;
            _progress.AllowClose = true;
            _progress.Close();
            _progress = null;
            if (_restoreOwner && !_owner.IsClosePending && !_owner.IsVisible)
            {
                _owner.Show();
                _owner.Activate();
            }
        }
    }
}
