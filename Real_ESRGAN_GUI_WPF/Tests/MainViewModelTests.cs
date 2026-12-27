using Real_ESRGAN_GUI_WPF.Services;
using Real_ESRGAN_GUI_WPF.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF.Tests
{
    internal static partial class Regression
    {
        // 在创建任何 Application 或 Window 之前，用受控交互和独立配置验证主视图模型。
        private sealed class WindowStub : IMainWindowService, IBatchPresentation
        {
            internal int Picks, About, Errors, Disposed, Questions;
            internal bool Discard;
            public string[] PickImages() { Picks++; return null; }
            public void ShowAbout() => About++;
            public Task ShowErrorAsync(Exception error) { Errors++; return Task.CompletedTask; }
            public Task<bool> ConfirmDiscardAsync(Exception error) { Questions++; return Task.FromResult(Discard); }
            public IBatchPresentation CreateBatchView(CancellationTokenSource cancellation) => this;
            public void SelectInput(string path, ImageCapacityEstimate capacity) { }
            public void StartFile(string path, int number, int total) => throw new InvalidOperationException("Unexpected engine startup");
            public void SetProgress(int percent) { }
            public void Dispose() => Disposed++;
        }

        private static void TestMainViewModel()
        {
            var ui = new WindowStub();
            var store = new ConfigurationStore(Here("vm.xml"));
            var settings = new AppSettings("en-US", new UpscaleOptions(UpscaleOptions.VideoModel, "3", "webp"));
            var vm = new MainViewModel(settings, store, null, ui);
            var changes = new HashSet<string>();
            vm.PropertyChanged += (sender, e) => changes.Add(e.PropertyName);
            Check(vm.Scale == "3" && vm.CanSelectScale && vm.ScaleHint == null, "VM loads selectable scale");
            vm.Scale = null;
            Check(vm.Scale == "3" && changes.Count == 0, "VM ignores transient selector resets");
            var scales = vm.Scales;
            vm.Model = UpscaleOptions.DefaultModel;
            vm.Scale = "2";
            Check(vm.Scale == "4" && !vm.CanSelectScale && vm.Scales.Count == 1 &&
                vm.Scales == scales && scales[0] == "4" && changes.IsSupersetOf(new[] { "Model", "Scale", "CanSelectScale", "ScaleHint" }), "VM normalizes dependent selection");
            vm.LanguageCommand.Execute("zh-TW");
            Check(vm.IsTraditionalChinese && vm["OpenImages"] == "開啟圖片" && changes.Contains("Item[]") &&
                store.Load().Language == "zh-TW", "VM updates localized bindings and persists language");
            vm.LanguageCommand.Execute("invalid");
            Check(vm.IsTraditionalChinese && vm.ScaleHint == Localization.Get("FixedScale"), "VM rejects unknown language");
            vm.OpenCommand.Execute(null);
            vm.AboutCommand.Execute(null);
            Check(ui.Picks == 1 && ui.About == 1 && ui.Errors == 0 && vm.OpenCommand.CanExecute(null), "VM picker cancellation and about");
            Check(vm.CanDrop(new[] { "a.JPG", "b.webp" }) && !vm.CanDrop(new[] { "a.jpg", "bad.txt" }), "VM drop eligibility");
            vm.Extension = "jpg";
            Check(vm.TryClose(true) && store.Load().Options.Extension == "jpg" && !vm.OpenCommand.CanExecute(null), "VM close saves options");

            var badPath = Here("not-a-directory");
            File.WriteAllText(badPath, "test");
            var conflict = new MainViewModel(settings, new ConfigurationStore(Path.Combine(badPath, "vm.xml")), null, ui);
            int requests = 0;
            conflict.CloseRequested += () => requests++;
            Check(!conflict.TryClose(true) && conflict.OpenCommand.CanExecute(null) && ui.Questions == 1 && requests == 0,
                "VM vetoes close when save and discard fail");
            ui.Discard = true;
            Check(!conflict.TryClose(true) && requests == 1 && conflict.TryClose(true) && ui.Questions == 2,
                "VM discard requests one deferred close without retrying save");

            using (var started = new ManualResetEventSlim())
            using (var release = new ManualResetEventSlim())
            {
                var processor = new BatchProcessor(() => { started.Set(); release.Wait(5000); }, null, null);
                var busy = new MainViewModel(settings, store, processor, ui);
                int closed = 0;
                busy.CloseRequested += () => closed++;
                var pending = busy.RunBatchAsync(new[] { "sample.png" });
                try
                {
                    Check(started.Wait(3000) && !busy.OpenCommand.CanExecute(null) && !busy.CanDrop(new[] { "x.jpg" }), "VM locks input during validation");
                    busy.OpenCommand.Execute(null);
                    Check(ui.Picks == 1 && !busy.TryClose(true) && closed == 0, "VM prevents reentry and waits for cancellation");
                }
                finally { release.Set(); }
                Check(pending.Wait(5000) && !pending.Result && closed == 1 && ui.Disposed == 1 && ui.Errors == 0,
                    "VM cancellation disposes presentation before requesting close");
            }
        }
    }
}
