using System;
using System.Windows.Input;
using Real_ESRGAN_GUI_WPF.Infrastructure;

namespace Real_ESRGAN_GUI_WPF.ViewModels
{
    /// <summary>关于窗口的文本和命令。</summary>
    internal sealed class AboutViewModel : ObservableObject
    {
        private const string GithubUrl = "https://github.com/Latte-Yogurt";
        private const string LicenseUrl = "https://www.gnu.org/licenses/gpl-3.0.html";

        private readonly Action<string> _openUrl;
        private string _title;
        private string _applicationTitle;
        private string _githubText;
        private string _licenseText;
        private string _confirmText;
        private string _copyrightText;

        internal AboutViewModel(Action<string> openUrl = null)
        {
            _openUrl = openUrl;
            GithubCommand = new RelayCommand(() => Open(GithubUrl));
            LicenseCommand = new RelayCommand(() => Open(LicenseUrl));
            ConfirmCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
            ApplyLanguage();
        }

        public string Title
        {
            get { return _title; }
            private set { SetProperty(ref _title, value); }
        }

        public string ApplicationTitle
        {
            get { return _applicationTitle; }
            private set { SetProperty(ref _applicationTitle, value); }
        }

        public string GithubText
        {
            get { return _githubText; }
            private set { SetProperty(ref _githubText, value); }
        }

        public string LicenseText
        {
            get { return _licenseText; }
            private set { SetProperty(ref _licenseText, value); }
        }

        public string ConfirmText
        {
            get { return _confirmText; }
            private set { SetProperty(ref _confirmText, value); }
        }

        public string CopyrightText
        {
            get { return _copyrightText; }
            private set { SetProperty(ref _copyrightText, value); }
        }

        public ICommand GithubCommand { get; }
        public ICommand LicenseCommand { get; }
        public ICommand ConfirmCommand { get; }

        internal event EventHandler CloseRequested;

        internal void ApplyLanguage()
        {
            Title = Localization.Get("AboutTitle");
            ApplicationTitle = "Real ESRGAN GUI";
            GithubText = Localization.Get("GithubPage");
            LicenseText = Localization.Get("License");
            ConfirmText = Localization.Get("Confirm");
            CopyrightText = BuildCopyrightText();
        }

        private void Open(string url)
        {
            _openUrl?.Invoke(url);
        }

        private static string BuildCopyrightText()
        {
            const int startYear = 2024;
            int currentYear = DateTime.Now.Year;
            return currentYear == startYear
                ? $"Copyright © {startYear} LatteYogurt. All rights reserved."
                : $"Copyright © {startYear}-{currentYear} LatteYogurt. All rights reserved.";
        }
    }
}
