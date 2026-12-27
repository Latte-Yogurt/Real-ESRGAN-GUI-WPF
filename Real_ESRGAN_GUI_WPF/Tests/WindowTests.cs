using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;

namespace Real_ESRGAN_GUI_WPF.Tests
{
    internal static partial class Regression
    {
        private static void TestNoDispatcher()
        {
            int calls = 0;
            MessageService.AskYesNo("test", answer => { if (!answer) calls++; });
            MessageService.ShowError("test", () => { calls++; throw new InvalidOperationException(); });
            var ask = MessageService.AskYesNoAsync("test");
            var tasks = Task.WhenAll(ask, MessageService.ShowErrorAsync("test"), MessageService.ShowInfoAsync("test"),
                MessageService.ShowWarningAsync("test"), MessageService.WaitForIdleAsync());
            Check(tasks.Wait(1500) && calls == 2 && !ask.Result, "no application completes requests");
        }

        // 离屏测试没有 Show/Loaded，需要让排队的初始数据绑定先完成。
        private static void FlushBindings() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Loaded);

        // 直接对照构建时的设计稿，不用另一套硬编码尺寸充当期望值。
        private static void CheckWindowLayout(Window window)
        {
            string name = window.GetType().Name;
            XElement design;
            using (var stream = typeof(Regression).Assembly.GetManifestResourceStream("Views." + name + ".xaml"))
                design = XElement.Load(stream);

            Check(window.Width == (double)design.Attribute("Width") &&
                window.Height.Equals((double?)design.Attribute("Height") ?? double.NaN) &&
                window.MinWidth == ((double?)design.Attribute("MinWidth") ?? 0) &&
                window.MinHeight == ((double?)design.Attribute("MinHeight") ?? 0) &&
                window.MaxWidth == ((double?)design.Attribute("MaxWidth") ?? double.PositiveInfinity) &&
                window.MaxHeight == ((double?)design.Attribute("MaxHeight") ?? double.PositiveInfinity),
                "window bounds match XAML: " + name);
            Check(window.FontFamily.Source == (string)design.Attribute("FontFamily") &&
                window.FontSize == (double)design.Attribute("FontSize") &&
                window.UseLayoutRounding == (bool)design.Attribute("UseLayoutRounding") &&
                TextOptions.GetTextFormattingMode(window).ToString() == (string)design.Attribute("TextOptions.TextFormattingMode"),
                "text metrics match XAML: " + name);
            if (window is MainWindow || window is MessageWindow)
                Check(window.SizeToContent == SizeToContent.Height && double.IsNaN(window.Height),
                    "content height has no competing fixed height: " + name);
        }

        private static void TestLayout(MainWindow main)
        {
            FlushBindings();
            CheckWindowLayout(main);
            var bar = ItemsControl.ItemsControlFromItemContainer(main.LanguageMenu);
            Check(bar is Menu && bar.Items.Count == 2 && bar.Items[0] == main.LanguageMenu &&
                bar.Items[1] == main.AboutMenu, "only language and about remain in the main menu");
            var open = ((Grid)main.ModelLabel.Parent).Children.OfType<Button>().Single();
            var gesture = main.InputBindings.OfType<KeyBinding>().Single(k => k.Key == Key.O && k.Modifiers == ModifierKeys.Control);
            Check(open.Command != null && open.Command == gesture.Command && open.Command.CanExecute(null) &&
                AutomationProperties.GetAcceleratorKey(open) == "Ctrl+O" && main.AllowDrop, "open command, accelerator and drop survive menu removal");
            var model = main.ModelComboBox;
            var scale = main.ScaleComboBox;
            Check(Grid.GetRow(model) < Grid.GetRow(scale) && model.TabIndex < scale.TabIndex &&
                scale.TabIndex < main.ExtensionComboBox.TabIndex, "model precedes dependent scale visually and by Tab");
            Check(AutomationProperties.GetLabeledBy(model) == main.ModelLabel &&
                AutomationProperties.GetLabeledBy(scale) == main.ScaleLabel &&
                AutomationProperties.GetLabeledBy(main.ExtensionComboBox) == main.ExtensionLabel, "accessible selector names");
            foreach (var item in new[] { main.LangEnUS, main.LangZhCN, main.LangZhTW })
            {
                item.Command.Execute(item.CommandParameter);
                Check(AutomationProperties.GetName(open) == Localization.Get("OpenImages") &&
                    (string)main.LanguageMenu.Header == Localization.Get("LanguageMenu"), "localized button and menu: " + item.Header);
                Check((string)main.LanguageSelectMenu.Header == Localization.Get("LanguageSelect") &&
                    (string)main.AboutMenu.Header == Localization.Get("AboutMenu") &&
                    main.ModelLabel.Text == Localization.Get("Model") && main.ScaleLabel.Text == Localization.Get("Scale") &&
                    main.ExtensionLabel.Text == Localization.Get("Extension"), "visible labels follow language: " + item.Header);
                Check(item.IsChecked && (main.LangEnUS.IsChecked ? 1 : 0) + (main.LangZhCN.IsChecked ? 1 : 0) +
                    (main.LangZhTW.IsChecked ? 1 : 0) == 1, "one active language: " + item.Header);
                Check(!scale.IsEnabled && ToolTipService.GetShowOnDisabled(scale) &&
                    scale.ToolTip is string hint && hint.Contains("realesr-animevideov3") && hint == Localization.Get("FixedScale"),
                    "localized fixed scale explanation: " + item.Header);
            }
            if (SystemParameters.HighContrast) return;

            // 不打开桌面弹层；检查实际控件模板及其双向选择开关。
            model.ApplyTemplate();
            var surface = (Border)model.Template.FindName("Surface", model);
            Check(Grid.GetColumn(model) == 0 && Grid.GetColumnSpan(model) == 2 &&
                surface.Padding == model.Padding && surface.Padding.Left > main.ModelLabel.Margin.Left,
                "selector template reserves the label inset declared in XAML");
            var popup = model.Template.FindName("PART_Popup", model) as Popup;
            var toggle = model.Template.FindName("DropDownToggle", model) as ToggleButton;
            Check(popup?.Child != null && toggle != null && !toggle.Focusable && toggle.ClickMode == ClickMode.Press &&
                BindingOperations.GetBinding(toggle, ToggleButton.IsCheckedProperty)?.Mode == BindingMode.TwoWay,
                "selector keeps native popup and keyboard owner");
            Check(main.FontSize >= 12 && main.FontSize <= 13 && model.Height >= 30 && model.Height <= 34,
                "compact body with usable targets");
        }

        private sealed class HighlightProbe : ComboBoxItem
        {
            internal void Highlight() => IsHighlighted = true;
        }

        // 离屏展开实际弹层子树，检查选中底色和勾号会随选择移动，而不是只验证模板存在。
        private static void TestOptionsPopup(ComboBox box)
        {
            if (SystemParameters.HighContrast) return;
            box.ApplyTemplate();
            var popup = (Popup)box.Template.FindName("PART_Popup", box);
            var list = (Border)popup.Child;
            list.Measure(new Size(352, 300));
            list.Arrange(new Rect(0, 0, 352, list.DesiredSize.Height));
            list.UpdateLayout();
            int current = box.SelectedIndex;
            int next = (current + 1) % box.Items.Count;
            var first = (ComboBoxItem)box.ItemContainerGenerator.ContainerFromIndex(current);
            var second = (ComboBoxItem)box.ItemContainerGenerator.ContainerFromIndex(next);
            var surface = first.Template.FindName("Surface", first) as Border;
            var other = second.Template.FindName("Surface", second) as Border;
            Check(surface != null && other != null && surface.CornerRadius.TopLeft > 0 &&
                surface.CornerRadius.TopLeft < list.CornerRadius.TopLeft && first.FocusVisualStyle == null &&
                surface.ActualWidth >= 300, "inset rounded option surface: " + box.Name);
            var tick = (FrameworkElement)first.Template.FindName("SelectedMark", first);
            var selected = surface.Background;
            Check(selected is SolidColorBrush fill && fill.Color.A > 0 && selected != other.Background &&
                tick.Visibility == Visibility.Visible, "visible selection with check: " + box.Name);
            box.SelectedIndex = next;
            Check(other.Background == selected && surface.Background != selected && tick.Visibility != Visibility.Visible,
                "selection moves between rows: " + box.Name);
            box.SelectedIndex = current;

            var probe = new HighlightProbe { Style = box.ItemContainerStyle };
            probe.ApplyTemplate();
            var highlight = (Border)probe.Template.FindName("Surface", probe);
            probe.Highlight();
            Check(highlight.CornerRadius == surface.CornerRadius && highlight.Background != other.Background &&
                highlight.BorderBrush is SolidColorBrush edge && edge.Color.A > 0 && !probe.IsSelected,
                "navigation highlights a rounded row without selecting: " + box.Name);
        }

        // 构造真实 BAML 对象并触发控件事件，不显示窗口，不操作桌面。
        private static void TestWindows()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var restoredStore = new ComponentStore(Here("restored-cache"));
            var restoredPath = Directory.CreateDirectory(Here("restored-settings")).FullName;
            new ConfigurationStore(Path.Combine(restoredPath, Path.GetFileName(Parameters.XmlPath))).Save(
                new AppSettings("zh-CN", new UpscaleOptions(UpscaleOptions.VideoModel, "3", "webp")));
            var restored = new MainWindow(null, new AppSession(restoredPath, restoredStore, new SampleProbe(), new Recorder()));
            FlushBindings();
            Check((string)restored.ScaleComboBox.SelectedItem == "3", "restored video model shows saved scale");
            restored.ModelComboBox.SelectedIndex = 1;
            FlushBindings();
            Check((string)restored.ScaleComboBox.SelectedItem == "4" && !restored.ScaleComboBox.IsEnabled,
                "restored video to fixed model keeps a visible 4x selection");
            restored.Close();
            var messages = new MessageWindow();
            FlushBindings();
            CheckWindowLayout(messages);
            Check(messages.ConfirmButton.IsDefault && Grid.GetColumn(messages.ConfirmButton) == 1, "single-button layout");
            Check(!string.IsNullOrEmpty(AutomationProperties.GetName(messages.CloseButton)), "named dialog close button");
            messages.SetMessage("runtime question");
            Check(messages.QuestionText.Text == "runtime question" && messages.CancelButton.Visibility == Visibility.Collapsed,
                "single-button message does not inherit designer content or visibility");
            messages.ApplyYesNoButtons();
            Check(!messages.ConfirmButton.IsDefault && Grid.GetColumn(messages.ConfirmButton) == 0 && messages.CancelButton.Visibility == Visibility.Visible, "question layout");
            messages.SetMessage(new string('字', 2000));
            var dialog = (FrameworkElement)messages.Content;
            dialog.Measure(new Size(messages.Width, double.PositiveInfinity));
            dialog.Arrange(new Rect(dialog.DesiredSize));
            // ScrollViewer 在 LayoutUpdated 时才公布可滚动高度。
            dialog.UpdateLayout();
            var scroll = (ScrollViewer)messages.QuestionText.Parent;
            Check(dialog.DesiredSize.Height > messages.MinHeight && dialog.DesiredSize.Height <= messages.MaxHeight &&
                scroll.ScrollableHeight > 0 && messages.ConfirmButton.ActualHeight > 0,
                "long message scrolls within the dialog height limit");
            int called = 0;
            messages.SetClosedCallback(x => called += 10);
            messages.SetClosedCallback(x => called += x ? 100 : 1);
            bool veto = true;
            messages.Closing += (s, e) => { e.Cancel = veto; veto = false; };
            messages.Confirm();
            messages.Cancel();
            Check(called == 1 && !messages.Confirmed, "one callback after close veto");

            var progress = new ProcessWindow();
            FlushBindings();
            CheckWindowLayout(progress);
            Check(!string.IsNullOrEmpty(AutomationProperties.GetName(progress.CloseButton)) &&
                !string.IsNullOrEmpty(AutomationProperties.GetName(progress.MinimizeButton)), "named progress actions");
            Check(progress.ProcessBar.Value == 0 && progress.PromptText.Text == Localization.Get("ProcessWaiting"),
                "progress starts with runtime waiting text and no sample progress");
            progress.SetProgress(-100);
            Check(progress.ProcessBar.Value == 0, "progress minimum");
            progress.SetProgress(1000);
            Check(progress.ProcessBar.Value == 100 && progress.ProgressTitle.Text.EndsWith("100%"), "progress maximum and numeric label");
            progress.SetStatus(new string('W', 240));
            var panel = (FrameworkElement)progress.Content;
            panel.Measure(new Size(progress.Width, progress.Height));
            panel.Arrange(new Rect(0, 0, progress.Width, progress.Height));
            Check(progress.PromptText.ActualHeight > 0 && progress.PromptText.ActualHeight <= 2 * progress.PromptText.LineHeight &&
                progress.ProcessBar.TranslatePoint(new Point(0, progress.ProcessBar.ActualHeight), panel).Y <=
                progress.CancelButton.TranslatePoint(new Point(), panel).Y, "long status keeps progress and cancel separate");
            int cancelled = 0;
            progress.CancelRequested += (s, e) => cancelled++;
            progress.Close();
            Check(!progress.CloseButton.IsEnabled && !progress.CancelButton.IsEnabled, "both cancel affordances become inactive");
            progress.Close();
            progress.AllowClose = true;
            progress.Close();
            Check(cancelled == 1 && progress.Cancelled, "progress close gate");
            var about = new AboutWindow();
            FlushBindings();
            CheckWindowLayout(about);
            Check(about.Title == Localization.Get("AboutTitle") && about.GithubText.Text == Localization.Get("GithubPage") &&
                about.LicenseText.Text == Localization.Get("License"), "about displays localized runtime text");
            about.Close();

            var cache = new ComponentStore(Here("window-cache"));
            var engine = new Recorder();
            var session = new AppSession(_root, cache, new SampleProbe(), engine);
            Check(session.Error == null && session.Settings.Options.Factor == 4, "isolated startup");
            var main = new MainWindow(null, session);
            using (var cancel = new CancellationTokenSource())
            using (var view = new BatchView(main, cancel))
            {
                view.SelectInput(Here("one.png"), new ImageCapacityEstimate(2500, 2, ""));
                Check(Parameters.FilePath == Here("one.png") && Parameters.DirectoryPath == _root && Parameters.FileName == "one"
                    && Parameters.SelectedGpuIndex == 2 && Parameters.OutputPixelLimit == 2500, "compatibility snapshot");
                view.SelectInput(Here("two.webp"), null);
                Check(Parameters.SelectedGpuIndex == -1 && Parameters.OutputPixelLimit == 0, "compatibility snapshot reset");
            }
            TestLayout(main);
            TestOptionsPopup(main.ModelComboBox);
            TestOptionsPopup(main.ExtensionComboBox);
            main.ModelComboBox.SetCurrentValue(Selector.SelectedItemProperty, "realesr-animevideov3");
            Check(main.ScaleComboBox.IsEnabled && main.ScaleComboBox.ToolTip == null, "selectable scale clears fixed hint");
            TestOptionsPopup(main.ScaleComboBox);
            main.ScaleComboBox.SetCurrentValue(Selector.SelectedItemProperty, "2");
            Check(main.ScaleComboBox.Items.Count == 3 && Parameters.Scale == "2", "video model scale selection");
            main.ModelComboBox.SelectedIndex = 1;
            Check(!main.ScaleComboBox.IsEnabled && main.ScaleComboBox.ToolTip != null, "return to fixed scale");
            Check(main.ScaleComboBox.Items.Count == 1 && (string)main.ScaleComboBox.SelectedItem == "4", "fixed model resets scale");
            main.ExtensionComboBox.SetCurrentValue(Selector.SelectedItemProperty, "webp");
            Check(new[] { main.ModelComboBox, main.ScaleComboBox, main.ExtensionComboBox }.All(box =>
                BindingOperations.IsDataBound(box, Selector.SelectedItemProperty) &&
                BindingOperations.IsDataBound(box, ItemsControl.ItemsSourceProperty)), "all selectors keep bindings after edits");
            main.LangZhTW.Command.Execute(main.LangZhTW.CommandParameter);
            Check((string)main.LanguageMenu.Header == "語言" && session.Configuration.Load().Language == "zh-TW", "language event and persistence");

            var previous = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
            try
            {
                var pending = main.RunBatchAsync(new[] { Here("missing.png") });
                Check(!main.OpenButton.Command.CanExecute(null) && !main.OpenButton.IsEnabled, "open command disabled during batch");
                var duplicate = main.RunBatchAsync(new[] { Here("one.png") });
                Check(duplicate.IsCompleted && !duplicate.Result, "reentry before first progress");
                bool closed = false;
                main.Closed += (sender, args) => closed = true;
                main.Close();
                Check(!closed, "window close waits for batch cleanup");
                var frame = new DispatcherFrame();
                pending.ContinueWith(t => frame.Continue = false, TaskScheduler.Default);
                Dispatcher.PushFrame(frame);
                Check(!pending.Result && engine.Devices.Count == 0, "cancel during validation");
                app.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Check(closed, "window closes after cleanup");
                Check(!main.OpenButton.Command.CanExecute(null), "open command stays disabled after close");
            }
            finally { SynchronizationContext.SetSynchronizationContext(previous); }
            var saved = session.Configuration.Load();
            Check(saved.Options.Extension == "webp" && saved.Options.Model == "realesrgan-x4plus-anime" && saved.Options.Scale == "4", "close saves complete selection");

            var ask = MessageService.AskYesNoAsync("shutdown");
            var idle = MessageService.WaitForIdleAsync();
            var other = MessageService.ShowErrorAsync("shutdown");
            Check(!idle.IsCompleted && !ask.IsCompleted, "queued before dispatch");
            app.Dispatcher.InvokeShutdown();
            Check(Task.WhenAll(ask, other, idle, MessageService.WaitForIdleAsync()).Wait(3000) && !ask.Result, "dispatcher shutdown drains pending tasks");
        }
    }
}
