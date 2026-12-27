using System;
using System.Windows.Input;
using Real_ESRGAN_GUI_WPF.Infrastructure;

namespace Real_ESRGAN_GUI_WPF.ViewModels
{
    /// <summary>处理进度窗口的状态和命令。</summary>
    internal sealed class ProcessViewModel : ObservableObject
    {
        private string _title;
        private string _statusText;
        private string _cancelText;
        private string _minimizeText;
        private int _progress;
        private bool _hasProgress;
        private bool _allowClose;
        private bool _cancelRequested;

        internal ProcessViewModel()
        {
            MinimizeCommand = new RelayCommand(
                () => MinimizeRequested?.Invoke(this, EventArgs.Empty));
            CancelCommand = new RelayCommand(RequestCancel, () => !_cancelRequested);
            ApplyLanguage();
        }

        public string Title
        {
            get { return _title; }
            private set
            {
                if (SetProperty(ref _title, value)) OnPropertyChanged(nameof(ProgressTitle));
            }
        }

        public string ProgressTitle
        {
            get
            {
                if (string.IsNullOrEmpty(_title)) return string.Empty;
                return _hasProgress ? _title + "   " + _progress + "%" : _title;
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set { SetProperty(ref _statusText, value); }
        }

        public string CancelText
        {
            get { return _cancelText; }
            private set { SetProperty(ref _cancelText, value); }
        }

        public string MinimizeText
        {
            get { return _minimizeText; }
            private set { SetProperty(ref _minimizeText, value); }
        }

        public int Progress
        {
            get { return _progress; }
            private set
            {
                if (SetProperty(ref _progress, value)) OnPropertyChanged(nameof(ProgressTitle));
            }
        }

        public bool AllowClose
        {
            get { return _allowClose; }
            set { SetProperty(ref _allowClose, value); }
        }

        public bool Cancelled => _cancelRequested;
        public bool IsCancelEnabled => !_cancelRequested;

        public ICommand MinimizeCommand { get; }
        public ICommand CancelCommand { get; }

        internal event EventHandler CancelRequested;
        internal event EventHandler MinimizeRequested;

        internal void ApplyLanguage()
        {
            Title = Localization.Get("ProcessWindowTitle");
            StatusText = Localization.Get("ProcessWaiting");
            CancelText = Localization.Get("CancelTaskButton");
            MinimizeText = Localization.Get("Minimize");
        }

        internal void SetStatus(string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) StatusText = text;
        }

        internal void SetProgress(int percent)
        {
            bool first = !_hasProgress;
            _hasProgress = true;
            Progress = Math.Max(0, Math.Min(100, percent));
            if (first) OnPropertyChanged(nameof(ProgressTitle));
        }

        internal void RequestCancel()
        {
            if (_cancelRequested) return;
            _cancelRequested = true;
            OnPropertyChanged(nameof(Cancelled));
            OnPropertyChanged(nameof(IsCancelEnabled));
            (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
