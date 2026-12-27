using Real_ESRGAN_GUI_WPF.ViewModels;
using Real_ESRGAN_GUI_WPF.Views;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;

namespace Real_ESRGAN_GUI_WPF
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly string[] _startupFiles;

        public bool CloseRequested => _viewModel == null;
        public bool HasStartupFiles => _startupFiles?.Length > 0;
        public int ExitCode { get; private set; }
        internal bool IsClosePending => _viewModel?.IsClosePending ?? true;

        public MainWindow(string[] args) : this(args, AppSession.Open()) { }

        internal MainWindow(string[] args, AppSession session)
        {
            InitializeComponent();
            if (session.Error != null)
            {
                Parameters.CurrentLanguage = session.Settings?.Language ?? Localization.DetectDefaultLanguage();
                ExitCode = 1;
                MessageService.ShowError(BatchView.Describe(session.Error));
                return;
            }

            _startupFiles = args;
            _viewModel = new MainViewModel(session.Settings, session.Configuration, session.Processor, new MainWindowService(this));
            _viewModel.CloseRequested += () => Dispatcher.BeginInvoke(new Action(Close));
            WindowTheme.Apply(this);
            DataContext = _viewModel;
        }

        internal async Task RunStartupAsync()
        {
            ExitCode = await RunBatchAsync(_startupFiles) ? 0 : 1;
            await MessageService.WaitForIdleAsync();
        }

        // 旧调用方仍可从主窗启动批次；正常启动由 App 等待并统一返回退出码。
        public async void StartStartupBatch()
        {
            if (_viewModel == null || !_viewModel.OpenCommand.CanExecute(null)) return;
            await RunStartupAsync();
            Application.Current?.Shutdown(ExitCode);
        }

        internal Task<bool> RunBatchAsync(string[] files) => _viewModel?.RunBatchAsync(files) ?? Task.FromResult(false);
        public void KillEngineIfRunning() => _viewModel?.CancelBatch();

        private static string[] DroppedFiles(DragEventArgs e) => e.Data.GetData(DataFormats.FileDrop) as string[];

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = _viewModel?.CanDrop(DroppedFiles(e)) == true ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private async void Window_Drop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            await RunBatchAsync(DroppedFiles(e));
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_viewModel != null && !_viewModel.TryClose(!HasStartupFiles)) e.Cancel = true;
        }
    }
}
