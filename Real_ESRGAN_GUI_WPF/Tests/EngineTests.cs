using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Real_ESRGAN_GUI_WPF.Tests
{
    internal static partial class Regression
    {
        private static void TestOutput()
        {
            var time = new DateTime(2026, 1, 2, 3, 4, 5);
            string input = Here("cat_x4_03-04-05.png");
            File.WriteAllText(input, "source");
            using (var output = new OutputFile(input, Options, time))
            {
                File.WriteAllText(output.TemporaryPath, "first");
                string target = output.Publish();
                Check(File.ReadAllText(input) == "source" && target == Here("cat_x4_03-04-05_2.png"), "same-second input protected");
            }
            using (var output = new OutputFile(input, Options, time))
            {
                File.WriteAllText(output.TemporaryPath, "second");
                Check(output.Publish() == Here("cat_x4_03-04-05_3.png"), "same-second duplicate protected");
            }
            using (var output = new OutputFile(Here("cat_01-02-03.jpg"), new UpscaleOptions(null, null, "jpg"), time))
            {
                File.WriteAllText(output.TemporaryPath + ".png", "alpha");
                Check(output.Publish() == Here("cat_01-02-03_x4_03-04-05.jpg.png"), "keep plain time and alpha suffix");
            }
            using (var output = new OutputFile(Here("cat_01-02-03_x4_03-04-05.jpg.png"), Options, time.AddSeconds(1)))
            {
                File.WriteAllText(output.TemporaryPath, "reprocessed");
                Check(output.Publish() == Here("cat_01-02-03_x4_03-04-06.png"), "strip prior alpha result suffix");
            }
            using (var output = new OutputFile(Here("ordinary.jpg.png"), Options, time))
            {
                File.WriteAllText(output.TemporaryPath, "ordinary");
                Check(output.Publish() == Here("ordinary.jpg_x4_03-04-05.png"), "keep ordinary compound name");
            }
            using (var output = new OutputFile(input, Options, time))
            {
                File.WriteAllText(output.TemporaryPath, "");
                Throws<ProcessingException>(() => output.Publish(), "empty result is not success");
            }
            // 外部读取暂存文件时，清理失败仍应可见，但不应跳过另一条暂存路径。
            using (var output = new OutputFile(input, Options, time))
            {
                string path = output.TemporaryPath;
                File.WriteAllText(path, "locked");
                File.WriteAllText(path + ".png", "alternate");
                using (File.OpenRead(path))
                {
                    Throws<IOException>(() => output.Publish(), "locked result is not published");
                    Throws<IOException>(output.Dispose, "staging lock remains observable");
                    Check(File.Exists(path) && !File.Exists(path + ".png"), "clean alternate staging file despite lock");
                }
            }
        }

        private sealed class SampleProbe : IHardwareMemoryProbe
        {
            internal long Bytes = 1000000;
            public HardwareMemorySample Read() => new HardwareMemorySample
            {
                VulkanProbeSucceeded = true, SelectedGpuIndex = 4, SelectedGpuMemoryBytes = Bytes, AvailablePhysicalMemoryBytes = Bytes
            };
        }

        private sealed class Recorder : IBatchView, IImageEngine
        {
            internal readonly List<int> Devices = new List<int>();
            internal readonly List<string> Errors = new List<string>();
            internal int Starts;
            internal int Percent;
            internal Action OnRun;
            public void SetProgress(int percent) => Percent = percent;
            public void SelectInput(string path, ImageCapacityEstimate capacity) { }
            public void StartFile(string path, int number, int total) => Starts++;
            public Task ShowErrorAsync(Exception error) { Errors.Add(error.Message); return Task.CompletedTask; }
            public Task RunAsync(string path, UpscaleOptions options, int gpu, IProgress<int> progress, CancellationToken token)
            {
                Devices.Add(gpu);
                OnRun?.Invoke();
                return Task.CompletedTask;
            }
        }

        private static void TestBatch()
        {
            string png = Here("one.png"), unknown = Here("unknown.webp");
            File.WriteAllBytes(png, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
            File.WriteAllText(unknown, "no WIC header");
            var view = new Recorder();
            var memory = new SampleProbe();
            var processor = new BatchProcessor(() => { }, memory, view);
            bool ok = processor.RunAsync(new[] { "bad.exe", Here("missing.png"), png, unknown }, Options, view, CancellationToken.None).GetAwaiter().GetResult();
            Check(!ok && view.Errors.SequenceEqual(new[] { "UnsupportedFile", "InputMissing" }), "bad file does not abort batch");
            Check(view.Starts == 2 && view.Percent == 100 && view.Devices.SequenceEqual(new[] { 4, -1 }), "per-file GPU reset and progress");
            memory.Bytes = 100;
            Check(!processor.RunAsync(new[] { png }, Options, view, CancellationToken.None).Result && view.Errors.Last() == "ImageTooLarge" && view.Starts == 2, "reject before showing progress");
            memory.Bytes = 0;
            Check(!processor.RunAsync(new[] { png }, Options, view, CancellationToken.None).Result && view.Errors.Last() == "HardwareMemoryUnavailable", "no budget rejected");
            var broken = new BatchProcessor(() => { throw new IOException(); }, memory, view);
            Check(!broken.RunAsync(new[] { png, png }, Options, view, CancellationToken.None).Result && view.Errors.Count == 5 && view.Errors.Last() == "ComponentsMissing", "fatal component error stops batch");
            using (var stop = new CancellationTokenSource())
            {
                view.OnRun = stop.Cancel;
                Check(!processor.RunAsync(new[] { unknown, unknown }, Options, view, stop.Token).Result && view.Starts == 3 && view.Errors.Count == 5, "cancel between files");
            }
        }

        private sealed class Reporter : IProgress<int>
        {
            internal readonly List<int> Values = new List<int>();
            internal Action Cancel;
            public void Report(int value) { Values.Add(value); Cancel?.Invoke(); }
        }

        // 仅在用例自己的目录中生成合成数据。以本测试进程充当子进程，不运行内嵌引擎。
        private static int FakeEngine(string[] args)
        {
            if (args.Length < 8 || args[0] != "-i" || args[2] != "-o") return 20;
            string input = args[1], output = args[3], directory = Path.GetDirectoryName(input);
            if (!Path.GetFileName(directory).StartsWith("esr-tests-", StringComparison.Ordinal) ||
                Path.GetDirectoryName(output) != directory || !Path.GetFileName(output).StartsWith("~esr-", StringComparison.Ordinal)) return 21;
            using (var self = Process.GetCurrentProcess())
                File.AppendAllText(input + ".calls", $"engine pid={self.Id} start={self.StartTime:o} {Environment.CommandLine}\n");
            if (Path.GetFileName(input).StartsWith("channels-", StringComparison.Ordinal))
            {
                File.WriteAllText(output, args.Contains("-x") ? "tta" : "normal");
                return 0;
            }
            string mode = File.ReadAllText(input);
            if (mode == "missing") return 0;
            if (mode == "crash") return unchecked((int)0xC0000005);
            if (mode == "cancel")
            {
                File.WriteAllText(output, "partial");
                Console.Error.WriteLine("10%");
                using (var blocker = new ManualResetEvent(false)) blocker.WaitOne(TimeSpan.FromSeconds(8));
                return 23;
            }
            if (mode == "retry" || mode == "twice")
            {
                if (Environment.GetEnvironmentVariable("ESR_TEST_RETRY") != "yes" || mode == "twice")
                {
                    File.WriteAllText(output, "partial");
                    Console.WriteLine("INVALID GPU DEVICE");
                    return 2;
                }
                if (args.Contains("-g")) return 24;
            }
            for (int i = 0; i < 1500; i++)
            {
                Console.WriteLine(new string('s', 100));
                Console.Error.WriteLine(new string('e', 100));
            }
            Console.Error.WriteLine("75.9%");
            File.WriteAllText(output, "complete");
            return 0;
        }

        private static void TestChannels(EngineRunner engine)
        {
            void Verify(string name, byte[] data, string scale, bool tta)
            {
                string input = Here("channels-" + name);
                File.WriteAllBytes(input, data);
                var options = new UpscaleOptions(UpscaleOptions.VideoModel, scale, "png");
                engine.RunAsync(input, options, 0, new Reporter(), CancellationToken.None).GetAwaiter().GetResult();
                string pattern = Path.GetFileNameWithoutExtension(input) + "_x" + scale + "_*.png";
                string output = Directory.GetFiles(_root, pattern).Single();
                Check(File.ReadAllText(output) == (tta ? "tta" : "normal"), "engine mode " + name);
            }
            byte[] Png(PixelFormat format, params byte[] pixel)
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(1, 1, 96, 96, format, null, pixel, pixel.Length)));
                using (var buffer = new MemoryStream())
                {
                    encoder.Save(buffer);
                    return buffer.ToArray();
                }
            }
            var transparent = Png(PixelFormats.Bgra32, 1, 2, 3, 100);
            Verify("transparent.PNG", transparent, "2", true);
            Verify("opaque.png", Png(PixelFormats.Bgra32, 1, 2, 3, 255), "3", true);
            Verify("four.png", transparent, "4", false);
            Verify("rgb.png", Png(PixelFormats.Bgr24, 1, 2, 3), "2", false);
            Verify("rgb.jpg", new byte[] { 0xff, 0xd8 }, "3", false);
            // 引擎按内容解码。改后缀不能让四通道输入绕过兼容处理。
            Verify("renamed.jpg", transparent, "2", true);
            Verify("renamed.jpeg", transparent, "3", true);
            Verify("renamed-rgb.webp", Png(PixelFormats.Bgr24, 1, 2, 3), "3", false);
            // 只模拟 RIFF 首块：WIC 是否安装 WebP 解码器不应改变参数选择。
            var header = System.Text.Encoding.ASCII.GetBytes("RIFF....WEBPVP8L..../\0\0\0\0");
            Verify("lossless-rgb.webp", header, "3", false);
            header[24] = 0x10;
            Verify("alpha.webp", header, "2", true);
            Verify("renamed-webp.jpg", header, "3", true);
            header[15] = (byte)'X';
            header[20] = 0x10;
            Verify("extended.webp", header, "3", true);
            header[20] = 0;
            Verify("no-alpha.webp", header, "3", false);
            header[15] = (byte)' ';
            Verify("lossy.webp", header, "2", false);
            Verify("truncated.webp", new byte[2], "2", true);
        }

        private static void TestEngine()
        {
            var start = new ProcessStartInfo { UseShellExecute = false };
            start.EnvironmentVariables.Remove(VulkanGuard.DisableAmdLayer);
            VulkanGuard.Apply(start);
            Check(start.EnvironmentVariables[VulkanGuard.DisableAmdLayer] == "1", "child AMD layer override");
            start.EnvironmentVariables[VulkanGuard.DisableAmdLayer] = "custom";
            start.EnvironmentVariables["VK_DRIVER_FILES"] = "custom";
            VulkanGuard.Apply(start);
            Check(start.EnvironmentVariables[VulkanGuard.DisableAmdLayer] == "custom" && !VulkanGuard.TryRestrictToNvidia(start), "respect explicit driver environment");
            var engine = new EngineRunner(Assembly.GetExecutingAssembly().Location, info =>
            {
                info.EnvironmentVariables["ESR_TEST_RETRY"] = "yes";
                return true;
            });
            TestChannels(engine);
            foreach (string mode in new[] { "retry", "twice", "missing", "crash", "cancel" })
            {
                string input = Here(mode + " test.png");
                File.WriteAllText(input, mode);
                using (var stop = new CancellationTokenSource())
                {
                    var reporter = new Reporter();
                    if (mode == "cancel") reporter.Cancel = stop.Cancel;
                    Action invoke = () => engine.RunAsync(input, Options, 3, reporter, stop.Token).GetAwaiter().GetResult();
                    if (mode == "retry")
                    {
                        invoke();
                        Check(reporter.Values.SequenceEqual(new[] { 0, 75 }), "retry and dual-stream progress");
                        Check(File.ReadAllText(Directory.GetFiles(_root, "retry test_x*.png").Single()) == "complete", "publish successful attempt only");
                    }
                    else if (mode == "cancel")
                        Throws<OperationCanceledException>(invoke, "cancel live process");
                    else
                    {
                        var ex = Throws<ProcessingException>(invoke, mode);
                        string key = mode == "missing" ? "NoOutput" : mode == "crash" ? "EngineCrashed" : "EngineFailed";
                        Check(ex.Message == key, "mapped error " + mode);
                    }
                    string[] calls = File.ReadAllLines(input + ".calls");
                    foreach (string line in calls) Console.WriteLine(line);
                    Check(calls.Length == (mode == "retry" || mode == "twice" ? 2 : 1) && calls[0].Contains("-g 3"), "attempt count " + mode);
                    Check(!Directory.GetFiles(_root, "~esr-*").Any(), "staging cleanup " + mode);
                }
            }
        }
    }
}
