using System;
using System.Windows.Input;
using Real_ESRGAN_GUI_WPF.Infrastructure;

namespace Real_ESRGAN_GUI_WPF.ViewModels
{
    /// <summary>提示窗口状态及关闭命令。</summary>
    internal sealed class MessageViewModel : ObservableObject
    {
        private string _title;
        private string _message;
        private string _confirmText;
        private string _cancelText;
        private bool _showCancel;
        private bool _confirmed;
        private bool _closing;
        private bool _closed;
        private Action<bool> _onClosed;

        internal MessageViewModel()
        {
            ConfirmCommand = new RelayCommand(Confirm, () => CanRespond);
            CancelCommand = new RelayCommand(Cancel, () => CanRespond);
            CloseCommand = new RelayCommand(Cancel, () => CanRespond);
            ApplyOkButton();
            Title = Localization.Get("InfoTitle");
        }

        public string Title
        {
            get { return _title; }
            private set { SetProperty(ref _title, value); }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        public string ConfirmText
        {
            get { return _confirmText; }
            private set { SetProperty(ref _confirmText, value); }
        }

        public string CancelText
        {
            get { return _cancelText; }
            private set { SetProperty(ref _cancelText, value); }
        }

        public bool ShowCancel
        {
            get { return _showCancel; }
            private set
            {
                if (!SetProperty(ref _showCancel, value)) return;
                OnPropertyChanged(nameof(IsConfirmDefault));
            }
        }

        public bool IsConfirmDefault => !ShowCancel;
        public bool IsClosed => _closed;
        public bool CanRespond => !_closing && !_closed;
        public bool Confirmed => _confirmed;

        public ICommand ConfirmCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand CloseCommand { get; }

        internal event EventHandler CloseRequested;

        internal void ApplyYesNoButtons()
        {
            ConfigureButtons(true);
        }

        internal void ApplyOkButton()
        {
            ConfigureButtons(false);
        }

        private void ConfigureButtons(bool showCancel)
        {
            ConfirmText = Localization.Get("Confirm");
            CancelText = Localization.Get("CancelTaskButton");
            ShowCancel = showCancel;
        }

        internal void ApplyLanguage()
        {
            ConfirmText = Localization.Get("Confirm");
            CancelText = Localization.Get("CancelTaskButton");
        }

        internal void SetMessage(string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) Message = text;
        }

        internal void SetTitle(string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) Title = text;
        }

        internal void SetClosedCallback(Action<bool> onClosed)
        {
            _onClosed = onClosed;
        }

        internal void Confirm()
        {
            RequestClose(true);
        }

        internal void Cancel()
        {
            RequestClose(false);
        }

        internal void NotifyClosed()
        {
            if (_closed) return;
            _closed = true;
            _closing = false;
            OnPropertyChanged(nameof(IsClosed));
            OnPropertyChanged(nameof(CanRespond));
            (ConfirmCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CloseCommand as RelayCommand)?.RaiseCanExecuteChanged();
            var callback = _onClosed;
            _onClosed = null;
            callback?.Invoke(_confirmed);
        }

        internal void CompleteCloseAttempt(bool closed)
        {
            if (closed || _closed)
            {
                if (closed && !_closed) NotifyClosed();
                return;
            }

            _closing = false;
            _confirmed = false;
            OnPropertyChanged(nameof(Confirmed));
            OnPropertyChanged(nameof(CanRespond));
            (ConfirmCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CloseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        private void RequestClose(bool confirmed)
        {
            if (!CanRespond) return;
            _closing = true;
            _confirmed = confirmed;
            OnPropertyChanged(nameof(Confirmed));
            OnPropertyChanged(nameof(CanRespond));
            (ConfirmCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CloseCommand as RelayCommand)?.RaiseCanExecuteChanged();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
