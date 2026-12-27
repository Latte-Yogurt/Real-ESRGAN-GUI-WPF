using System;

namespace Real_ESRGAN_GUI_WPF
{
    internal static class ImageCapacityEstimator
    {
        /// <summary>显存取 70% 并留出 2.5 倍余量，当前可用内存取 55% 并留出 2 倍余量。RGBA 每像素 4 字节。</summary>
        internal static ImageCapacityEstimate Estimate(HardwareMemorySample sample)
        {
            if (sample == null) return new ImageCapacityEstimate(0, -1, "没有硬件探测结果。");

            bool hasRam = sample.AvailablePhysicalMemoryBytes > 0;
            bool hasGpu = sample.VulkanProbeSucceeded && sample.SelectedGpuMemoryBytes > 0;
            // 已读到但不足一个像素的预算为零，不能把它当作探测失败而回退到更大的另一项。
            long ram = hasRam ? (long)(sample.AvailablePhysicalMemoryBytes * 0.55m / (4 * 2m)) : 0;
            long gpu = hasGpu ? (long)(sample.SelectedGpuMemoryBytes * 0.70m / (4 * 2.5m)) : 0;
            long limit = hasGpu && hasRam ? Math.Min(gpu, ram) : Math.Max(gpu, ram);
            return new ImageCapacityEstimate(limit, hasGpu ? sample.SelectedGpuIndex : -1,
                sample.Diagnostic + (limit == 0 ? " 没有足够的内存或显存预算。" : string.Empty));
        }
    }
}
