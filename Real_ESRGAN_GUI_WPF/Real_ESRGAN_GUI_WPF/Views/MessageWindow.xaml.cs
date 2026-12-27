using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Real_ESRGAN_GUI_WPF.ViewModels;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 非模态提示窗：错误、警告和信息使用单按钮，询问使用确认和取消两个按钮。
    /// Esc 或关闭按钮表示取消；回车确认时不得覆盖用户已选中的取消或关闭按钮。
    /// </summary>
    public partial class MessageWindow : Window
    {
        private readonly MessageViewModel _viewModel;

        public MessageWindow()
        {
            InitializeComponent();
            _viewModel = new MessageViewModel();
            DataContext = _viewModel;
            _viewModel.CloseRequested += ViewModel_CloseRequested;
            WindowTheme.Apply(this);
            CloseButton.ToolTip = Localization.Get("Close");
            System.Windows.Automation.AutomationProperties.SetName(CloseButton, (string)CloseButton.ToolTip);
            Closed += Window_Closed;
            ConfigureButtonsView();
        }

        internal MessageViewModel ViewModel
        {
            get { return _viewModel; }
        }

        /// <summary>两键询问：确认在左，取消在右。</summary>
        public void ApplyYesNoButtons()
        {
            _viewModel.ApplyYesNoButtons();
            ConfigureButtonsView();
        }

        /// <summary>单键提示：只保留确定按钮。</summary>
        public void ApplyOkButton()
        {
            _viewModel.ApplyOkButton();
            ConfigureButtonsView();
        }

        private void ConfigureButtonsView()
        {
            // 中间列在双键时留白，单键时放置确认按钮；内容、可见性和
            // 默认按钮状态由 VM 绑定提供。
            Grid.SetColumn(ConfirmButton, _viewModel.ShowCancel ? 0 : 1);
            ConfirmButton.HorizontalAlignment = _viewModel.ShowCancel
                ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        }

        public void SetMessage(string text) => _viewModel.SetMessage(text);

        public void SetTitle(string text) => _viewModel.SetTitle(text);

        /// <summary>只有用户明确确认时才为 true。</summary>
        public bool Confirmed => _viewModel.Confirmed;

        /// <summary>替换关闭回调；多次设置也只通知最后一次指定的回调。</summary>
        public void SetClosedCallback(Action<bool> onClosed)
        {
            _viewModel.SetClosedCallback(onClosed);
        }

        public void Confirm()
        {
            _viewModel.Confirm();
        }

        public void Cancel()
        {
            _viewModel.Cancel();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _viewModel.NotifyClosed();
        }

        private void ViewModel_CloseRequested(object sender, EventArgs e)
        {
            try { Close(); }
            finally { _viewModel.CompleteCloseAttempt(_viewModel.IsClosed); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Cancel();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter && !CancelButton.IsKeyboardFocusWithin && !CloseButton.IsKeyboardFocusWithin)
            {
                Confirm();
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        private void TitleArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { /* 鼠标已抬起等无法拖动的情况，忽略。 */ }
            e.Handled = true;
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            if (IsActive && ConfirmButton.IsEnabled && ConfirmButton.IsVisible) ConfirmButton.Focus();
        }
    }
}
