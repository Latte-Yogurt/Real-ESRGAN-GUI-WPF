using System;
using System.IO;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>启动时组装实际依赖。初始化在主窗显示前完成，失败时不保存未加载的选项。</summary>
    internal sealed class AppSession
    {
        internal ConfigurationStore Configuration { get; }
        internal BatchProcessor Processor { get; }
        internal AppSettings Settings { get; }
        internal Exception Error { get; }

        internal static AppSession Open() => new AppSession(Parameters.WorkPath, ComponentManager.Default,
            new SystemHardwareMemoryProbe(), new EngineRunner(Parameters.RealesrganPath, VulkanGuard.TryRestrictToNvidia));

        internal AppSession(string directory, ComponentStore components, IHardwareMemoryProbe memory, IImageEngine engine)
        {
            Configuration = new ConfigurationStore(Path.Combine(directory, Path.GetFileName(Parameters.XmlPath)));
            Processor = new BatchProcessor(components.EnsureReady, memory, engine);
            bool writable = ComponentManager.CheckPathWritable(directory, out Exception error);
            Parameters.HasPermission = writable;
            if (!writable)
            {
                Error = new ProcessingException("PermissionDenied", directory, error?.Message);
                return;
            }
            try { Settings = Configuration.Load(); }
            catch (Exception ex) { Error = ex; return; }
            try { components.EnsureReady(); }
            catch (UnauthorizedAccessException ex) { Error = new ProcessingException("PermissionDenied", components.Root, ex.Message); }
            catch (Exception ex) { Error = new ProcessingException("ComponentsMissing", ex.Message); }
        }
    }
}
