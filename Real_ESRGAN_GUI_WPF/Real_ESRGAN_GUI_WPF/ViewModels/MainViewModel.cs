using Real_ESRGAN_GUI_WPF.Infrastructure;
using Real_ESRGAN_GUI_WPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF.ViewModels
{
    internal sealed class MainViewModel : ObservableObject
    {
        private readonly ConfigurationStore _configuration;
        private readonly BatchProcessor _processor;
        private readonly IMainWindowService _windows;
        private readonly ObservableCollection<string> _scales;
        private UpscaleOptions _options;
        private string _language;
        private volatile CancellationTokenSource _active;
        private bool _closeAfterBatch;
        private bool _confirmingDiscard;
        private bool _closing;

        internal MainViewModel(AppSettings settings, ConfigurationStore configuration,
            BatchProcessor processor, IMainWindowService windows)
        {
            _configuration = configuration;
            _processor = processor;
            _windows = windows;
            _language = Parameters.CurrentLanguage = settings.Language;
            _options = settings.Options;
            _scales = new ObservableCollection<string>(_options.Scales);
            Scales = new ReadOnlyObservableCollection<string>(_scales);
            PublishOptions();
            OpenCommand = new RelayCommand(OpenImages, () => CanStartBatch);
            LanguageCommand = new RelayCommand(value => SwitchLanguage(value as string));
            AboutCommand = new RelayCommand(_windows.ShowAbout);
        }

        public RelayCommand OpenCommand { get; }
        public RelayCommand LanguageCommand { get; }
        public RelayCommand AboutCommand { get; }
        public IList<string> Models => UpscaleOptions.Models;
        public IList<string> Extensions => UpscaleOptions.Extensions;
        public ReadOnlyObservableCollection<string> Scales { get; }
        public bool CanSelectScale => Scales.Count > 1;
        public string ScaleHint => CanSelectScale ? null : this["FixedScale"];

        public string Model
        {
            get => _options.Model;
            set
            {
                if (value == Model || !Models.Contains(value)) return;
                var previous = _options;
                _options = new UpscaleOptions(value, Scale, Extension);
                PublishOptions();
                OnPropertyChanged();
                if (previous.Scales == _options.Scales) return;
                // 4× 是所有模型的公共项。先选中它再收缩列表，保留 ItemsSource 和选中容器。
                if (previous.Scale != Scale) OnPropertyChanged(nameof(Scale));
                for (int i = _scales.Count - 1; i >= 0; i--)
                    if (!_options.Scales.Contains(_scales[i])) _scales.RemoveAt(i);
                for (int i = 0; i < _options.Scales.Count; i++)
                    if (!_scales.Contains(_options.Scales[i])) _scales.Insert(i, _options.Scales[i]);
                OnPropertyChanged(nameof(CanSelectScale));
                OnPropertyChanged(nameof(ScaleHint));
            }
        }

        public string Scale
        {
            get => _options.Scale;
            set
            {
                if (value == Scale || !_options.Scales.Contains(value)) return;
                _options = new UpscaleOptions(Model, value, Extension);
                PublishOptions();
                OnPropertyChanged();
            }
        }

        public string Extension
        {
            get => _options.Extension;
            set
            {
                if (value == Extension || !Extensions.Contains(value)) return;
                _options = new UpscaleOptions(Model, Scale, value);
                PublishOptions();
                OnPropertyChanged();
            }
        }

        // 仅供已有调用方观察。正在执行的批次始终使用不可变选项，不读取这些全局属性。
        private void PublishOptions()
        {
            Parameters.Model = Model;
            Parameters.Scale = Scale;
            Parameters.Extension = Extension;
        }

        public string this[string key] => Localization.Get(key);
        public bool IsSimplifiedChinese => _language == "zh-CN";
        public bool IsTraditionalChinese => _language == "zh-TW";
        public bool IsEnglish => _language == "en-US";
        public string OpenHint => this["OpenImages"] + "  (Ctrl+O)";
        public string OpenDescription => this["OpenImages"] + "\n" + this["DropHint"];

        private void SwitchLanguage(string language)
        {
            if (!Localization.IsSupported(language)) return;
            _language = Parameters.CurrentLanguage = language;
            OnPropertyChanged("Item[]");
            OnPropertyChanged(nameof(IsSimplifiedChinese));
            OnPropertyChanged(nameof(IsTraditionalChinese));
            OnPropertyChanged(nameof(IsEnglish));
            OnPropertyChanged(nameof(ScaleHint));
            OnPropertyChanged(nameof(OpenHint));
            OnPropertyChanged(nameof(OpenDescription));
            try { _configuration.Update("Language", language); }
            catch (Exception error) { _ = _windows.ShowErrorAsync(error); }
        }

        internal bool IsClosePending => _closing || _closeAfterBatch;
        private bool CanStartBatch => _active == null && !IsClosePending && !_confirmingDiscard;
        internal bool CanDrop(string[] files) => CanStartBatch && files?.Length > 0 && files.All(BatchProcessor.IsSupported);
        internal event Action CloseRequested;

        private async void OpenImages()
        {
            try { await RunBatchAsync(_windows.PickImages()); }
            catch (Exception error) { await _windows.ShowErrorAsync(error); }
        }

        internal async Task<bool> RunBatchAsync(string[] files)
        {
            if (!CanStartBatch || files == null || files.Length == 0) return false;
            using (var cancellation = new CancellationTokenSource())
            {
                _active = cancellation;
                try
                {
                    OpenCommand.RaiseCanExecuteChanged();
                    using (var view = _windows.CreateBatchView(cancellation))
                        return await _processor.RunAsync(files, _options, view, cancellation.Token);
                }
                catch (Exception error)
                {
                    if (!cancellation.IsCancellationRequested) await _windows.ShowErrorAsync(error);
                    return false;
                }
                finally
                {
                    _active = null;
                    OpenCommand.RaiseCanExecuteChanged();
                    if (_closeAfterBatch) CloseRequested?.Invoke();
                }
            }
        }

        internal void CancelBatch()
        {
            try { _active?.Cancel(); }
            catch (ObjectDisposedException) { /* ProcessExit 可能与批次结束并发。 */ }
        }

        // 关窗必须同步决定是否否决；异步清理或确认结束后，只请求视图再关一次。
        internal bool TryClose(bool saveSettings)
        {
            if (_active != null)
            {
                _closeAfterBatch = true;
                CancelBatch();
                return false;
            }
            if (_confirmingDiscard) return false;
            if (_closing) return true;
            _closeAfterBatch = false;
            if (saveSettings)
            {
                try { _configuration.Save(new AppSettings(_language, _options)); }
                catch (Exception error)
                {
                    _ = ConfirmDiscardAsync(error);
                    return false;
                }
            }
            _closing = true;
            OpenCommand.RaiseCanExecuteChanged();
            return true;
        }

        private async Task ConfirmDiscardAsync(Exception error)
        {
            _confirmingDiscard = true;
            OpenCommand.RaiseCanExecuteChanged();
            try { _closing = await _windows.ConfirmDiscardAsync(error); }
            finally
            {
                _confirmingDiscard = false;
                OpenCommand.RaiseCanExecuteChanged();
            }
            if (_closing) CloseRequested?.Invoke();
        }
    }
}
