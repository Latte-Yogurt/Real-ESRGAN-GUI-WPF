using Microsoft.Win32;
using Real_ESRGAN_GUI_WPF.Services;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Real_ESRGAN_GUI_WPF.Views
{
    internal sealed class MainWindowService : IMainWindowService
    {
        private readonly MainWindow _owner;
        internal MainWindowService(MainWindow owner) => _owner = owner;

        public string[] PickImages()
        {
            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = Localization.Get("ImageFiles") + "|*.jpg;*.jpeg;*.png;*.webp|JPG (*.jpg)|*.jpg|JPEG (*.jpeg)|*.jpeg|PNG (*.png)|*.png|WEBP (*.webp)|*.webp"
            };
            return dialog.ShowDialog(_owner) == true ? dialog.FileNames : null;
        }

        public void ShowAbout() => new AboutWindow { Owner = _owner }.ShowDialog();

        public Task ShowErrorAsync(Exception error) => MessageService.ShowErrorAsync(BatchView.Describe(error));

        public async Task<bool> ConfirmDiscardAsync(Exception error)
        {
            // 先让 WPF 完成上一次 Closing 否决，再显示询问窗口。
            await Dispatcher.Yield(DispatcherPriority.Normal);
            bool discard = await MessageService.AskYesNoAsync(string.Format(Localization.Get("DiscardSettings"), error.Message));
            if (!discard && !_owner.IsVisible) _owner.Show();
            return discard;
        }

        public IBatchPresentation CreateBatchView(CancellationTokenSource cancellation) => new BatchView(_owner, cancellation);
    }
}
