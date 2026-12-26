using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Real_ESRGAN_GUI_WPF
{
    public partial class MainWindow : Window
    {
        private static readonly string[] AllowedExtensions =
            { ".jpg", ".jpeg", ".png", ".webp" };

        // 界面初始化期间屏蔽各种 SelectedIndexChanged 事件
        private bool _isUiReady;

        // 窗口是否真的显示过。命令行批处理模式下窗口不会显示，
        // 此时 Left/Top 仍是 NaN，不能拿来保存位置
        private bool _isWindowShown;

        // 当前是否有处理任务在执行，避免重复触发并过滤过期的进度刷新
        private bool _isProcessing;

        // 正在运行的引擎子进程；窗口关闭时强制结束，避免主进程退出后残留孤儿进程
        private Process _engineProcess;

        // 窗口正在关闭：此时主动结束引擎导致的非零退出不应再弹错误框
        private bool _isClosing;

        // 命令行批处理失败时向操作系统报告的退出码
        private int _exitCode;

        /// <summary>为 true 时表示本次启动只是处理命令行文件，不需要显示窗口。</summary>
        public bool CloseRequested { get; private set; }

        /// <summary>命令行批处理失败时为 1，成功时为 0。</summary>
        public int ExitCode { get { return _exitCode; } }

        public MainWindow(string[] args)
        {
            InitializeComponent();

            Parameters.HasPermission = ComponentManager.CheckPathWritable(
                Parameters.WorkPath, out var permissionError);
            Parameters.IsCreatedNewFolder = true;

            if (!Parameters.HasPermission)
            {
                ShowPermissionError(Parameters.WorkPath, permissionError);
                _exitCode = 1;
                CloseRequested = true;
                return;
            }

            ConfigManager.EnsureValid(Parameters.XmlPath);

            Parameters.CurrentLanguage = ConfigManager.GetLanguage(Parameters.XmlPath);
            Parameters.OldScreenWidth = ConfigManager.GetScreenWidth(Parameters.XmlPath);
            Parameters.OldScreenHeight = ConfigManager.GetScreenHeight(Parameters.XmlPath);
            Parameters.Scale = ConfigManager.GetScale(Parameters.XmlPath);
            Parameters.Model = ConfigManager.GetModel(Parameters.XmlPath);
            Parameters.Extension = ConfigManager.GetExtension(Parameters.XmlPath);

            ApplyLanguage();
            BuildModelMenu();
            BuildExtensionMenu();
            BuildScaleMenu();

            _isUiReady = true;

            if (!ComponentManager.AllPresent())
            {
                ComponentManager.ExtractAll();
                if (!ComponentManager.AllPresent())
                {
                    ShowMessage(Localization.Get("ComponentsMissing"),
                                Localization.Get("ErrorTitle"),
                                MessageBoxImage.Error);
                    _exitCode = 1;
                    CloseRequested = true;
                    return;
                }
            }

            if (args != null && args.Length > 0)
            {
                // 命令行模式走同步路径，窗口还没显示过，不需要异步刷新进度
                _exitCode = RunBatchSync(args) ? 0 : 1;
                CloseRequested = true;
            }
        }

        // ---------- 界面语言 ----------

        private void ApplyLanguage()
        {
            Title = "Real ESRGAN";

            FileMenu.Header = Localization.Get("FileMenu");
            FileOpenMenu.Header = Localization.Get("FileOpen");
            FileExitMenu.Header = Localization.Get("FileExit");
            LanguageMenu.Header = Localization.Get("LanguageMenu");
            LanguageSelectMenu.Header = Localization.Get("LanguageSelect");
            AboutMenu.Header = Localization.Get("AboutMenu");
            AboutMenuItem.Header = Localization.Get("AboutItem");

            ScaleLabel.Text = Localization.Get("Scale");
            ModelLabel.Text = Localization.Get("Model");
            ExtensionLabel.Text = Localization.Get("Extension");
            if (!_isProcessing)
                ProcessText.Text = Localization.Get("StatusReady");
        }

        // ---------- 下拉菜单构建 ----------

        private void BuildModelMenu()
        {
            ModelComboBox.Items.Clear();
            ModelComboBox.Items.Add("realesrgan-x4plus");
            ModelComboBox.Items.Add("realesrgan-x4plus-anime");
            ModelComboBox.Items.Add("realesr-animevideov3");

            switch (Parameters.Model)
            {
                case "realesrgan-x4plus": ModelComboBox.SelectedIndex = 0; break;
                case "realesrgan-x4plus-anime": ModelComboBox.SelectedIndex = 1; break;
                case "realesr-animevideov3": ModelComboBox.SelectedIndex = 2; break;
                default: ModelComboBox.SelectedIndex = 0; break;
            }
        }

        private void BuildExtensionMenu()
        {
            ExtensionComboBox.Items.Clear();
            ExtensionComboBox.Items.Add("jpg");
            ExtensionComboBox.Items.Add("png");
            ExtensionComboBox.Items.Add("webp");

            switch (Parameters.Extension)
            {
                case "jpg": ExtensionComboBox.SelectedIndex = 0; break;
                case "png": ExtensionComboBox.SelectedIndex = 1; break;
                case "webp": ExtensionComboBox.SelectedIndex = 2; break;
                default: ExtensionComboBox.SelectedIndex = 1; break;
            }
        }

        /// <summary>
        /// 根据当前模型重建缩放选项。animevideov3 支持 2/3/4 倍，其它模型只有 4 倍。
        /// </summary>
        private void BuildScaleMenu()
        {
            bool wasReady = _isUiReady;
            _isUiReady = false;

            ScaleComboBox.Items.Clear();

            if (Parameters.Model == "realesr-animevideov3")
            {
                ScaleComboBox.Items.Add("2");
                ScaleComboBox.Items.Add("3");
                ScaleComboBox.Items.Add("4");

                switch (Parameters.Scale)
                {
                    case "2": ScaleComboBox.SelectedIndex = 0; break;
                    case "3": ScaleComboBox.SelectedIndex = 1; break;
                    default: ScaleComboBox.SelectedIndex = 2; break;
                }
            }
            else
            {
                ScaleComboBox.Items.Add("4");
                ScaleComboBox.SelectedIndex = 0;

                if (Parameters.Scale != "4")
                    Parameters.Scale = "4";
            }

            _isUiReady = wasReady;
        }

        // ---------- 主流程 ----------

        /// <summary>命令行/同步路径：逐个文件跑完，不刷新界面进度。</summary>
        private bool RunBatchSync(string[] files)
        {
            if (files == null || files.Length == 0) return true;
            if (files.Any(string.IsNullOrEmpty)) return false;

            bool allSucceeded = true;
            foreach (var file in files)
            {
                SetInputFile(file);
                if (!EnsureComponents())
                {
                    allSucceeded = false;
                    break;
                }
                if (!ValidateExtension(file))
                {
                    allSucceeded = false;
                    continue;
                }
                if (!ValidateImageSize(file))
                {
                    allSucceeded = false;
                    continue;
                }

                if (!RunRealesrganSync())
                    allSucceeded = false;
            }

            return allSucceeded;
        }

        /// <summary>界面/异步路径：逐个文件处理，实时刷新进度文字。</summary>
        private async Task RunBatchAsync(string[] files)
        {
            if (files == null || files.Length == 0) return;
            if (files.Any(string.IsNullOrEmpty)) return;

            foreach (var file in files)
            {
                SetInputFile(file);
                if (!EnsureComponents()) break;
                if (!ValidateExtension(file))
                    continue;
                if (!ValidateImageSize(file))
                    continue;

                await RunRealesrganAsync().ConfigureAwait(true);
            }
        }

        private static void SetInputFile(string file)
        {
            // 命令行传入的相对路径必须按当前工作目录解析成绝对路径，
            // 否则引擎在自身目录（WorkingDirectory）下会找不到输入文件
            var fullPath = Path.GetFullPath(file);
            Parameters.FilePath = fullPath;
            Parameters.FileName = Path.GetFileNameWithoutExtension(fullPath);
            Parameters.DirectoryPath = Path.GetDirectoryName(fullPath);
        }

        private bool EnsureComponents()
        {
            if (ComponentManager.AllPresent()) return true;

            ComponentManager.ExtractAll();
            if (!ComponentManager.AllPresent())
            {
                ShowMessage(Localization.Get("ComponentsMissing"),
                            Localization.Get("ErrorTitle"),
                            MessageBoxImage.Error);
                return false;
            }
            return true;
        }

        private bool ValidateExtension(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;

            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                ShowMessage(Localization.Get("UnsupportedFile"),
                            Localization.Get("ErrorTitle"),
                            MessageBoxImage.Error);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 在启动引擎前检查按当前倍数放大后的像素数，避免巨大的输出缓冲区导致引擎崩溃。
        /// 读取不到尺寸时返回 true，让引擎按原有流程处理。
        /// </summary>
        private bool ValidateImageSize(string filePath)
        {
            int width;
            int height;
            if (!ImageSizeGuard.TryGetPixelSize(filePath, out width, out height))
                return true;

            int scale;
            if (!int.TryParse(Parameters.Scale, out scale) || scale <= 0)
                return true;

            // 每批任务都按当前机器此刻的可用内存与显存重新计算本次动态上界，不使用固定经验上限。
            ImageCapacityEstimate capacity = ImageCapacityEstimator.Estimate();
            long maxOutputPixels = capacity.MaxOutputPixels;
            Console.WriteLine("图片容量预算：" + capacity.Diagnostic);
            if (!capacity.HasUsableBudget)
            {
                ShowMessage(string.Format(Localization.Get("HardwareMemoryUnavailable"),
                            capacity.Diagnostic),
                        Localization.Get("ErrorTitle"), MessageBoxImage.Error);
                return false;
            }

            // 阈值和引擎使用同一 GPU 索引，避免探测一块卡、推理却用另一块卡。
            Parameters.SelectedGpuIndex = capacity.GpuDeviceIndex;
            Parameters.OutputPixelLimit = maxOutputPixels;

            long outputWidth;
            long outputHeight;
            if (!ImageSizeGuard.ExceedsOutputLimit(width, height, scale,
                                                    maxOutputPixels,
                                                    out outputWidth, out outputHeight))
            {
                return true;
            }

            decimal outputMegapixels = (decimal)outputWidth * outputHeight / 1000000m;
            decimal maxMegapixels = maxOutputPixels / 1000000m;
            ShowMessage(string.Format(Localization.Get("ImageTooLarge"),
                    width, height, scale, outputWidth, outputHeight,
                    outputMegapixels.ToString("0.#"), maxMegapixels.ToString("0.#")),
                Localization.Get("ErrorTitle"), MessageBoxImage.Error);
            return false;
        }

        /// <summary>命令行批处理走同步路径，等待引擎结束。</summary>
        private bool RunRealesrganSync()
        {
            if (_isProcessing) return false;

            string outputPath = BuildOutputPath(out _);
            var startInfo = BuildStartInfo(outputPath);

            _isProcessing = true;
            bool success = false;
            try
            {
                var result = RunEngine(startInfo);

                // 少数机器上问题出在 ICD 本身而非图层，此时退回到只用 NVIDIA 的 ICD 再试一次
                if (result.ExitCode != 0
                    && LooksLikeGpuDeviceFailure(result.StdErr, result.StdOut)
                    && VulkanGuard.TryRestrictToNvidia(startInfo))
                {
                    result = RunEngine(startInfo);
                }

                if (!_isClosing)
                    success = HandleEngineResult(outputPath, result);
            }
            catch (Exception ex)
            {
                if (!_isClosing)
                    ShowMessage($"启动 Real-ESRGAN 失败：{ex.Message}",
                                Localization.Get("ErrorTitle"), MessageBoxImage.Error);
            }
            finally
            {
                _isProcessing = false;
                ResetProcessText();
            }

            return success;
        }

        /// <summary>界面触发时走异步路径，边读引擎输出边刷新进度文字。</summary>
        private async Task RunRealesrganAsync()
        {
            if (_isProcessing) return;

            string outputPath = BuildOutputPath(out _);
            var startInfo = BuildStartInfo(outputPath);

            _isProcessing = true;
            try
            {
                var result = await RunEngineAsync(startInfo, true);

                // 少数机器上问题出在 ICD 本身而非图层，此时退回到只用 NVIDIA 的 ICD 再试一次
                if (result.ExitCode != 0
                    && LooksLikeGpuDeviceFailure(result.StdErr, result.StdOut)
                    && VulkanGuard.TryRestrictToNvidia(startInfo))
                {
                    result = await RunEngineAsync(startInfo, true);
                }

                if (!_isClosing)
                    HandleEngineResult(outputPath, result);
            }
            catch (Exception ex)
            {
                if (!_isClosing)
                    ShowMessage($"启动 Real-ESRGAN 失败：{ex.Message}",
                                Localization.Get("ErrorTitle"), MessageBoxImage.Error);
            }
            finally
            {
                _isProcessing = false;
                ResetProcessText();
            }
        }

        /// <summary>生成输出文件路径与对应的启动参数。</summary>
        private string BuildOutputPath(out string timestamp)
        {
            timestamp = DateTime.Now.ToString("HH-mm-ss");

            // 上一次处理留下的完整后缀（_x倍数_时间戳）会被剥离，避免反复处理时后缀叠加；
            // 用户原文件名里恰好包含“_时间戳”时则保留。
            string baseName = Regex.Replace(
                Parameters.FileName, @"_x[234]_\d{2}-\d{2}-\d{2}$", "",
                RegexOptions.IgnoreCase);
            string outputName = $"{baseName}_x{Parameters.Scale}_{timestamp}.{Parameters.Extension}";
            return Path.Combine(Parameters.DirectoryPath, outputName);
        }

        private ProcessStartInfo BuildStartInfo(string outputPath)
        {
            string arguments =
                $"-i \"{Parameters.FilePath}\" -o \"{outputPath}\" -n {Parameters.Model} -s {Parameters.Scale}";
            if (Parameters.SelectedGpuIndex >= 0)
                arguments += " -g " + Parameters.SelectedGpuIndex;

            var startInfo = new ProcessStartInfo
            {
                FileName = Parameters.RealesrganPath,
                Arguments = arguments,
                UseShellExecute = false,
                // 引擎输出已被重定向，始终不创建控制台窗口，避免弹出版 cmd 窗口
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,

                // 引擎按自身所在目录去找 models\，显式指定工作目录可避免路径歧义
                WorkingDirectory = Parameters.RealesrganFolderPath
            };

            // 双显卡（核显 + 独显）机器上，AMD 显卡驱动自带的 Vulkan 图层会破坏物理设备枚举，
            // 导致引擎直接报 "invalid gpu device"。这里只给引擎子进程套上环境变量，不动系统设置。
            VulkanGuard.Apply(startInfo);
            return startInfo;
        }

        private bool HandleEngineResult(string outputPath, EngineResult result)
        {
            if (result.ExitCode != 0)
            {
                if (result.ExitCode == -1073741819)
                {
                    ShowMessage(string.Format(Localization.Get("EngineCrashed"), result.ExitCode),
                                Localization.Get("ErrorTitle"), MessageBoxImage.Error);
                    return false;
                }

                string detail = string.IsNullOrWhiteSpace(result.StdErr) ? result.StdOut : result.StdErr;
                if (!string.IsNullOrEmpty(detail) && detail.Length > 1200)
                {
                    detail = detail.Substring(0, 600) + "\r\n...\r\n" +
                             detail.Substring(detail.Length - 500);
                }
                ShowMessage($"Real-ESRGAN 执行失败（退出码 {result.ExitCode}）：{detail}",
                            Localization.Get("ErrorTitle"), MessageBoxImage.Error);
                return false;
            }
            else if (!File.Exists(outputPath) && !File.Exists(outputPath + ".png"))
            {
                // 引擎在输入损坏等情况下仍可能返回 0，但不会生成输出文件；
                // 输入带 alpha 且目标为 jpg/webp 时引擎会改为输出 .png 后缀，需一并排查
                ShowMessage($"Real-ESRGAN 没有生成输出文件：{outputPath}",
                            Localization.Get("ErrorTitle"), MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private sealed class EngineResult
        {
            public int ExitCode;
            public string StdErr = string.Empty;
            public string StdOut = string.Empty;
        }

        /// <summary>启动引擎并等待结束，同时取回标准输出与错误输出。</summary>
        private EngineResult RunEngine(ProcessStartInfo startInfo)
        {
            using (var proc = Process.Start(startInfo))
            {
                // 放进 Job：主进程正常退出、被结束或崩溃时引擎随之终止，不留孤儿进程
                EngineJob.Assign(proc);

                _engineProcess = proc;
                try
                {
                    // 两个流同时读，否则引擎输出较多时可能互相堵塞
                    var errTask = proc.StandardError.ReadToEndAsync();
                    var outTask = proc.StandardOutput.ReadToEndAsync();

                    proc.WaitForExit();

                    return new EngineResult
                    {
                        ExitCode = proc.ExitCode,
                        StdErr = errTask.Result,
                        StdOut = outTask.Result
                    };
                }
                finally
                {
                    _engineProcess = null;
                }
            }
        }

        /// <summary>
        /// 启动引擎并异步逐行读取 stderr（引擎的百分比进度写在错误输出上），
        /// 读到一行就刷新一次 ProcessText；同时完整收集 stdout/stderr 供失败诊断。
        /// </summary>
        private async Task<EngineResult> RunEngineAsync(ProcessStartInfo startInfo, bool reportProgress)
        {
            using (var proc = Process.Start(startInfo))
            {
                // 放进 Job：主进程正常退出、被结束或崩溃时引擎随之终止，不留孤儿进程
                EngineJob.Assign(proc);

                _engineProcess = proc;
                try
                {
                    // 两个流同时读，否则引擎输出较多时可能互相堵塞
                    var errTask = ReadStreamAsync(proc.StandardError, reportProgress);
                    var outTask = proc.StandardOutput.ReadToEndAsync();

                    await Task.Run(() => proc.WaitForExit()).ConfigureAwait(false);

                    return new EngineResult
                    {
                        ExitCode = proc.ExitCode,
                        StdErr = await errTask.ConfigureAwait(false),
                        StdOut = await outTask.ConfigureAwait(false)
                    };
                }
                finally
                {
                    _engineProcess = null;
                }
            }
        }

        private async Task<string> ReadStreamAsync(StreamReader reader, bool reportProgress)
        {
            var sb = new StringBuilder();
            string line;
            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                sb.AppendLine(line);
                if (reportProgress)
                    TryReportProgress(line);
            }
            return sb.ToString();
        }

        private void TryReportProgress(string line)
        {
            int percent;
            if (!EngineProgress.TryParsePercent(line, out percent)) return;
            if (_isClosing) return;

            int current = percent;
            try
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_isProcessing && !_isClosing)
                        ProcessText.Text = string.Format(Localization.Get("StatusProcessing"), current);
                }));
            }
            catch
            {
                // 窗口已关闭、Dispatcher 已停止时忽略过期的进度刷新
            }
        }

        private void ResetProcessText()
        {
            if (_isClosing) return;
            ProcessText.Text = Localization.Get("StatusReady");
        }

        /// <summary>判断失败原因是否是 Vulkan 设备枚举失败。</summary>
        private static bool LooksLikeGpuDeviceFailure(string stderr, string stdout)
        {
            string text = (stderr ?? string.Empty) + "\n" + (stdout ?? string.Empty);

            return text.IndexOf("invalid gpu device", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("vkEnumeratePhysicalDevices failed", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// 主进程退出前调用（关闭窗口 / 进程退出事件）：若引擎还在运行就强制结束，
        /// 防止主进程被关闭或崩溃后 realesrgan.exe 作为孤儿进程继续跑。
        /// </summary>
        public void KillEngineIfRunning()
        {
            var proc = _engineProcess;
            if (proc == null) return;

            try
            {
                if (!proc.HasExited) proc.Kill();
            }
            catch
            {
                // 进程已经退出或句柄失效，忽略
            }
        }

        // ---------- 事件处理 ----------

        private void ScaleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady) return;
            Parameters.Scale = ScaleComboBox.SelectedItem?.ToString() ?? "4";
        }

        private void ModelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady) return;
            Parameters.Model = ModelComboBox.SelectedItem?.ToString() ?? "realesrgan-x4plus";
            BuildScaleMenu();
        }

        private void ExtensionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady) return;
            Parameters.Extension = ExtensionComboBox.SelectedItem?.ToString() ?? "png";
        }

        private async void FileOpenMenu_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JPG (*.jpg)|*.jpg|JPEG (*.jpeg)|*.jpeg|PNG (*.png)|*.png|WEBP (*.webp)|*.webp"
            };

            if (dialog.ShowDialog(this) != true) return;

            Parameters.FilePath = dialog.FileName;
            Parameters.FileName = Path.GetFileNameWithoutExtension(dialog.FileName);
            Parameters.DirectoryPath = Path.GetDirectoryName(dialog.FileName);

            if (!EnsureComponents()) return;
            if (!ValidateExtension(dialog.FileName)) return;
            if (!ValidateImageSize(dialog.FileName)) return;
            await RunRealesrganAsync();
        }

        private void FileExitMenu_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LangZhCN_Click(object sender, RoutedEventArgs e) => SwitchLanguage("zh-CN");
        private void LangZhTW_Click(object sender, RoutedEventArgs e) => SwitchLanguage("zh-TW");
        private void LangEnUS_Click(object sender, RoutedEventArgs e) => SwitchLanguage("en-US");

        private void SwitchLanguage(string language)
        {
            Parameters.CurrentLanguage = language;
            ApplyLanguage();
            ConfigManager.Update(Parameters.XmlPath, "Language", language);
        }

        private void AboutMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var about = new AboutWindow { Owner = this };
            about.ShowDialog();
        }

        // ---------- 拖放 ----------

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.None;

            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null || files.Length == 0) return;

            bool allValid = files.All(f =>
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                return AllowedExtensions.Contains(ext);
            });

            if (allValid)
                e.Effects = DragDropEffects.Copy;

            e.Handled = true;
        }

        private async void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null || files.Length == 0) return;

            e.Handled = true;
            await RunBatchAsync(files);
        }

        // ---------- 窗口位置与配置自动保存 ----------

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 窗口真正显示过才允许回写位置，见 SaveLocation 的说明
            _isWindowShown = true;

            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;

            double fallbackX = (screenW - Width) / 2;
            double fallbackY = (screenH - Height) / 2;

            int savedX = ConfigManager.GetLocationX(Parameters.XmlPath, (int)fallbackX);
            int savedY = ConfigManager.GetLocationY(Parameters.XmlPath, (int)fallbackY);

            // 屏幕尺寸变了就用中心位置，避免窗口跑到看不见的地方
            bool screenChanged =
                Parameters.OldScreenWidth != (int)screenW ||
                Parameters.OldScreenHeight != (int)screenH;

            if (screenChanged || !IsOnScreen(savedX, savedY))
            {
                Left = fallbackX;
                Top = fallbackY;
            }
            else
            {
                Left = savedX;
                Top = savedY;
            }
        }

        private bool IsOnScreen(int x, int y)
        {
            double virtualLeft = SystemParameters.VirtualScreenLeft;
            double virtualTop = SystemParameters.VirtualScreenTop;
            double virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
            double virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

            return x >= virtualLeft - 10 && x <= virtualRight - 50 &&
                   y >= virtualTop - 10 && y <= virtualBottom - 50;
        }

        /// <summary>
        /// 窗口关闭（按钮、菜单退出、Alt+F4、任务栏关闭等）时自动保存配置。
        /// 原来的“保存配置”按钮已删除，改为关闭时统一在此写入。
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _isClosing = true;
            KillEngineIfRunning();
            SaveSettings();
            SaveLocation();
        }

        /// <summary>保存当前界面选择（语言/倍数/模型/格式）。</summary>
        private void SaveSettings()
        {
            ConfigManager.Update(Parameters.XmlPath, "Language", Parameters.CurrentLanguage);
            ConfigManager.Update(Parameters.XmlPath, "Scale", Parameters.Scale);
            ConfigManager.Update(Parameters.XmlPath, "Model", Parameters.Model);
            ConfigManager.Update(Parameters.XmlPath, "Extension", Parameters.Extension);
        }

        private void SaveLocation()
        {
            // 命令行批处理模式下窗口从未显示，Left/Top 还是 NaN，
            // 此时回写会把用户保存的窗口位置冲掉，所以这里必须跳过
            if (!_isWindowShown) return;
            if (double.IsNaN(Left) || double.IsNaN(Top)) return;

            ConfigManager.Update(Parameters.XmlPath, "LocationX", ((int)Left).ToString());
            ConfigManager.Update(Parameters.XmlPath, "LocationY", ((int)Top).ToString());
            ConfigManager.Update(Parameters.XmlPath, "ScreenWidth",
                ((int)SystemParameters.PrimaryScreenWidth).ToString());
            ConfigManager.Update(Parameters.XmlPath, "ScreenHeight",
                ((int)SystemParameters.PrimaryScreenHeight).ToString());
        }

        // ---------- 错误提示 ----------

        private void ShowPermissionError(string path, Exception ex)
        {
            var msg = string.Format(Localization.Get("PermissionDenied"), path, ex?.Message ?? "");
            ShowMessage(msg, Localization.Get("ErrorTitle"), MessageBoxImage.Error);
        }

        private void ShowMessage(string message, string title, MessageBoxImage icon)
        {
            MessageBox.Show(this, message, title, MessageBoxButton.OK, icon);
        }
    }
}
