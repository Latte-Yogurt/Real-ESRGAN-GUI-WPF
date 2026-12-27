using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Real_ESRGAN_GUI_WPF.Tests
{
    // 用 MSBuild 构建本工程，执行 Real_ESRGAN_GUI_WPF.Tests.exe。所有写入使用独立临时目录。
    internal static partial class Regression
    {
        private static string _root;
        private static int _passed, _failed;
        private static readonly UpscaleOptions Options = new UpscaleOptions(null, null, null);
        private static string Here(string name) => Path.Combine(_root, name);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0) return FakeEngine(args);
            _root = Path.Combine(Path.GetTempPath(), "esr-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            Console.WriteLine("root=" + _root);
            try
            {
                Run("options", TestOptions);
                Run("progress", TestProgress);
                Run("limits", TestLimits);
                Run("language", TestLanguage);
                Run("config", TestConfig);
                Run("atomic", TestAtomic);
                Run("components", TestComponents);
                Run("output", TestOutput);
                Run("batch", TestBatch);
                Run("engine", TestEngine);
                Run("no dispatcher", TestNoDispatcher);
                Run("main view model", TestMainViewModel);
                Run("dialog view models", TestDialogViewModels);
                Run("windows", TestWindows);
            }
            finally
            {
                // 临时目录只由该进程创建；如有异常，保留现场供诊断。
                if (_failed == 0) RemoveTestDirectory(new DirectoryInfo(_root));
            }
            Console.WriteLine($"passed={_passed} failed={_failed}");
            return _failed == 0 ? 0 : 1;
        }

        private static void RemoveTestDirectory(DirectoryInfo directory)
        {
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(directory.FullName);
            foreach (var child in directory.GetDirectories()) RemoveTestDirectory(child);
            foreach (var file in directory.GetFiles())
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(file.FullName);
                file.Delete();
            }
            directory.Delete();
        }

        private static void Run(string name, Action action)
        {
            try { action(); Console.WriteLine("OK " + name); }
            catch (Exception ex) { _failed++; Console.WriteLine("FAIL " + name + ": " + ex); }
        }

        private static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
            _passed++;
            Console.WriteLine("PASS " + name);
        }

        private static T Throws<T>(Action action, string name) where T : Exception
        {
            try { action(); }
            catch (T ex) { Check(true, name); return ex; }
            throw new InvalidOperationException("Expected " + typeof(T).Name + ": " + name);
        }

        private static void TestOptions()
        {
            Check(Options.Model == "realesrgan-x4plus" && Options.Factor == 4 && Options.Extension == "png", "defaults");
            foreach (string model in new[] { "realesrgan-x4plus", "realesrgan-x4plus-anime", "realesr-animevideov3" })
                foreach (string scale in new[] { "2", "3", "4", "9" })
                {
                    var o = new UpscaleOptions(model, scale, "webp");
                    string expected = model == "realesr-animevideov3" && scale != "9" ? scale : "4";
                    Check(o.Model == model && o.Scale == expected && o.Extension == "webp", model + " x" + scale);
                }
            Check(BatchProcessor.IsSupported("X.JpEg") && BatchProcessor.IsSupported("x.WEBP") &&
                !BatchProcessor.IsSupported("x.png.foo") && !BatchProcessor.IsSupported("nul\0.png"), "input extensions");
        }

        private static void TestProgress()
        {
            foreach (string s in new[] { "-2%", "-0.1%", ".25%", "100.00000000000000001%", "101%", "NaN%", null })
                Check(!EngineProgress.TryParsePercent(s, out int p) && p == 0, "reject " + s);
            Check(EngineProgress.TryParsePercent("step: 101% / 42.98 %", out int v) && v == 42, "first valid percent");
            Check(EngineProgress.TryParsePercent("99.999999999999999999%", out v) && v == 99, "exact floor");
            Check(EngineProgress.TryParsePercent("100.00%", out v) && v == 100, "accept 100");
            Check(BatchProcessor.OverallPercent(2, 50, 3) == 83 && BatchProcessor.OverallPercent(2, 100, 3) == 100, "batch progress");
        }

        private static void TestLimits()
        {
            Check(!ImageSizeGuard.ExceedsOutputLimit(25, 4, 2, 400, out long w, out long h) && w == 50 && h == 8, "exact limit");
            Check(ImageSizeGuard.ExceedsOutputLimit(25, 4, 2, 399, out _, out _), "one pixel over");
            Check(ImageSizeGuard.ExceedsOutputLimit(int.MaxValue, int.MaxValue, int.MaxValue, long.MaxValue, out _, out _), "huge product");
            var sample = new HardwareMemorySample { AvailablePhysicalMemoryBytes = 16000, SelectedGpuMemoryBytes = 10000, SelectedGpuIndex = 3 };
            var estimate = ImageCapacityEstimator.Estimate(sample);
            Check(estimate.MaxOutputPixels == 1100 && estimate.GpuDeviceIndex == -1, "RAM-only fallback");
            sample.VulkanProbeSucceeded = true;
            estimate = ImageCapacityEstimator.Estimate(sample);
            Check(estimate.MaxOutputPixels == 700 && estimate.GpuDeviceIndex == 3, "smaller GPU budget");
            sample.AvailablePhysicalMemoryBytes = 1600;
            Check(ImageCapacityEstimator.Estimate(sample).MaxOutputPixels == 110, "smaller RAM budget");
            sample.AvailablePhysicalMemoryBytes = 1;
            Check(!ImageCapacityEstimator.Estimate(sample).HasUsableBudget, "insufficient RAM is not missing RAM");
            sample.AvailablePhysicalMemoryBytes = 0;
            Check(ImageCapacityEstimator.Estimate(sample).MaxOutputPixels == 700 && !ImageCapacityEstimator.Estimate(null).HasUsableBudget, "GPU-only and no sample");
        }

        private static void TestLanguage()
        {
            Parameters.CurrentLanguage = null;
            Check(Localization.Get("OpenImages") == "Open images" && Localization.Get("missing") == "missing", "English and key fallback");
            foreach (string lang in new[] { "zh-CN", "zh-TW", "en-US" })
            {
                Parameters.CurrentLanguage = lang;
                foreach (string key in new[] { "ImageTooLarge", "EngineFailed", "InputMissing", "NoOutput", "DiscardSettings", "ProcessFileStatus" })
                {
                    string text = Localization.Get(key);
                    Check(text != key && string.Format(text, 1, 2, 3, 4, 5, 6, 7).Length > 0, lang + " " + key);
                }
            }
        }

        private static void TestConfig()
        {
            string path = Here("settings.xml");
            var store = new ConfigurationStore(path);
            Check(store.Load().Options.Factor == 4 && File.Exists(path), "first-run defaults");
            File.WriteAllText(path, "<Configuration><Extra><Scale>2</Scale><LocationX>9</LocationX></Extra><Model>realesr-animevideov3</Model><Scale>3</Scale><Language>zh-TW</Language><LocationX>4</LocationX></Configuration>");
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Check(store.Load().Options.Factor == 3, "readable legacy file survives blocked migration");
            var settings = store.Load();
            Check(settings.Options.Factor == 3 && settings.Language == "zh-TW" && ConfigManager.GetScale(path) == "3", "read direct keys");
            store.Save(new AppSettings("en-US", Options));
            var xml = XDocument.Load(path).Root;
            Check(xml.Element("LocationX") == null && (string)xml.Element("Extra").Element("LocationX") == "9", "migrate top-level layout only");
            Check((string)xml.Element("Extra").Element("Scale") == "2" && (string)xml.Element("Scale") == "4", "write direct keys");
            ConfigManager.Update(path, "Extension", "jpg");
            ConfigManager.Update(path, "invalid key", "bad");
            Check(ConfigManager.GetExtension(path) == "jpg" && ConfigManager.GetModel(path) == Options.Model, "invalid update does not reset file");
            File.WriteAllText(path, "<Configuration><Language>bad</Language><Scale>8</Scale><Model>bad</Model><Extension>exe</Extension></Configuration>");
            Check(ConfigManager.GetScale(path) == "4" && ConfigManager.GetExtension(path) == "png" && ConfigManager.GetModel(path) == "realesrgan-x4plus" && Localization.IsSupported(ConfigManager.GetLanguage(path)), "invalid key defaults");
            File.WriteAllText(path, "<bad/>");
            Check(store.Load().Options.Factor == 4 && File.ReadAllText(Directory.GetFiles(_root, "settings.xml.*.bak").Single()) == "<bad/>", "wrong-root backup");
            File.WriteAllText(path, "<bad>");
            Check(store.Load().Options.Factor == 4 && Directory.GetFiles(_root, "settings.xml.*.bak")
                .Select(File.ReadAllText).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(new[] { "<bad/>", "<bad>" }),
                "malformed XML backup preserves earlier wrong-root backup");
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                Throws<IOException>(() => store.Save(settings), "locked config");
            Check(store.Load().Options.Factor == 4, "lock preserves values");
        }

        private static void TestAtomic()
        {
            string path = Here("atomic.xml");
            File.WriteAllText(path, "original");
            int count = Directory.GetFiles(_root).Length;
            Throws<IOException>(() => AtomicFile.Write(path, stream => { stream.WriteByte(1); throw new IOException(); }), "fault injection");
            Check(File.ReadAllText(path) == "original" && Directory.GetFiles(_root).Length == count, "atomic failure cleanup");
            Check(ComponentManager.CheckPathWritable(_root, out var error) && error == null && !Directory.GetFiles(_root, "~test_*").Any(), "permission probe cleanup");
            Check(!ComponentManager.CheckPathWritable(Here("absent"), out error) && error != null, "permission probe failure");
        }

        private static void TestComponents()
        {
            string root = Here("cache");
            var cache = new ComponentStore(root);
            Check(!cache.AllPresent(), "empty cache");
            cache.EnsureReady();
            Check(cache.AllPresent() && Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length == 13, "all embedded files");
            string model = Path.Combine(root, "models", "realesrgan-x4plus.param");
            byte[] original = File.ReadAllBytes(model);
            var changed = (byte[])original.Clone();
            changed[changed.Length - 1] ^= 1;
            var time = File.GetLastWriteTimeUtc(model);
            cache.EnsureReady();
            Check(File.GetLastWriteTimeUtc(model) == time, "current file not rewritten");
            File.WriteAllBytes(model, changed);
            File.SetLastWriteTimeUtc(model, time.AddSeconds(2));
            Check(!cache.AllPresent(), "same length changed byte");
            cache.EnsureReady();
            Check(File.ReadAllBytes(model).SequenceEqual(original), "model restored");
            File.WriteAllText(model, "truncated");
            File.SetAttributes(model, FileAttributes.ReadOnly);
            try
            {
                Throws<UnauthorizedAccessException>(cache.EnsureReady, "read-only blocked");
                Check(File.ReadAllText(model) == "truncated" && new FileInfo(model).IsReadOnly, "read-only kept");
            }
            finally { File.SetAttributes(model, FileAttributes.Normal); }
            File.Delete(model);
            Parallel.Invoke(cache.EnsureReady, new ComponentStore(root).EnsureReady);
            Check(File.ReadAllBytes(model).SequenceEqual(original) && cache.IsEngineCurrent(), "concurrent repair");
        }
    }
}
