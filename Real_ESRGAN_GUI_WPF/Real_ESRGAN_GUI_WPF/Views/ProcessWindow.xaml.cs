using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using Real_ESRGAN_GUI_WPF.ViewModels;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 展示当前文件与整批进度。窗口只负责请求取消，不直接操作引擎；
    /// 批次收尾后由调用方设置 AllowClose，再真正关闭窗口。
    /// </summary>
    public partial class ProcessWindow : Window
    {
        private readonly ProcessViewModel _viewModel;

        public ProcessWindow()
        {
            InitializeComponent();
            _viewModel = new ProcessViewModel();
            DataContext = _viewModel;
            _viewModel.CancelRequested += ViewModel_CancelRequested;
            _viewModel.MinimizeRequested += ViewModel_MinimizeRequested;
            AutomationProperties.SetName(MinimizeButton, _viewModel.MinimizeText);
            AutomationProperties.SetName(CloseButton, _viewModel.CancelText);
            WindowTheme.Apply(this);

            // 同一窗口可能多次加载，标题栏的两个 Grid 只需在创建时绑定一次。
            MinimizeButton.MouseLeftButtonDown += MinimizeButton_MouseLeftButtonDown;
            CloseButton.MouseLeftButtonDown += CloseButton_MouseLeftButtonDown;
            MinimizeButton.KeyDown += TitleButton_KeyDown;
            CloseButton.KeyDown += TitleButton_KeyDown;
        }

        /// <summary>关闭、取消和 Esc 共用一次取消请求。</summary>
        public event EventHandler CancelRequested;

        /// <summary>为 true 时允许窗口真正关闭；任务结束前始终为 false。</summary>
        internal ProcessViewModel ViewModel
        {
            get { return _viewModel; }
        }

        public bool AllowClose
        {
            get { return _viewModel.AllowClose; }
            set { _viewModel.AllowClose = value; }
        }

        public bool Cancelled => _viewModel.Cancelled;

        public void SetStatus(string text)
        {
            _viewModel.SetStatus(text);
        }

        public void SetProgress(int percent)
        {
            _viewModel.SetProgress(percent);
        }

        private void TitleButton_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter && e.Key != Key.Space) return;
            e.Handled = true;
            if (e.IsRepeat) return;
            if (sender == MinimizeButton) _viewModel.MinimizeCommand.Execute(null);
            else RequestCancel();
        }

        private void MinimizeButton_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _viewModel.MinimizeCommand.Execute(null);
            e.Handled = true;
        }

        private void ViewModel_MinimizeRequested(object sender, EventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            RequestCancel();
            e.Handled = true;
        }

        private void TitleArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                // 双击标题区域：在最小化与还原之间切换。
                WindowState = WindowState == WindowState.Minimized
                    ? WindowState.Normal
                    : WindowState.Minimized;
                e.Handled = true;
                return;
            }

            // 允许按住标题区域拖动这个无边框窗口。
            try { DragMove(); }
            catch (InvalidOperationException) { /* 鼠标已抬起等无法拖动的情况，忽略。 */ }
            e.Handled = true;
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_viewModel.AllowClose) return;

            // Alt+F4 等关闭动作只请求取消，重复关闭也要等到任务收尾。
            e.Cancel = true;
            RequestCancel();
        }

        private void RequestCancel()
        {
            _viewModel.CancelCommand.Execute(null);
        }

        private void ViewModel_CancelRequested(object sender, EventArgs e)
        {
            CancelRequested?.Invoke(this, e);
        }
    }
}
