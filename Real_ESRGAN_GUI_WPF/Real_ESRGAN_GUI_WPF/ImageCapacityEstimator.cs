using System;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 根据硬件实测容量计算的本次输出像素预算；这个预算就是当前机器/本次运行的上界。
    /// </summary>
    internal sealed class ImageCapacityEstimate
    {
        internal long MaxOutputPixels;
        internal long GpuPixelBudget;
        internal long RamPixelBudget;
        internal bool VulkanProbeSucceeded;
        internal bool HasUsableBudget;
        internal int GpuDeviceIndex;
        internal string GpuDeviceName = string.Empty;
        internal string Diagnostic = string.Empty;
    }

    internal static class ImageCapacityEstimator
    {
        // RGBA 每像素 4 字节；GPU 预算只取所选独显的专用显存容量并保留 2.5 倍综合余量
        // （模型、驱动、暂存与碎片），系统内存按当前可用量保留 2 倍综合余量。
        // 这些是容量余量系数，不存在固定像素数值上限。
        private const double GpuCapacityFactor = 0.70;
        private const double GpuOverheadFactor = 2.5;
        private const double GpuBytesPerPixel = 4.0;

        private const double RamUsableFactor = 0.55;
        private const double RamOverheadFactor = 2.0;
        private const double RamBytesPerPixel = 4.0;

        /// <summary>当前可用物理内存在实际占用前的预算，与显存预算取较小值。</summary>
        internal static ImageCapacityEstimate Estimate(HardwareMemorySample sample)
        {
            var estimate = new ImageCapacityEstimate();
            if (sample == null)
            {
                estimate.Diagnostic = "没有硬件探测结果。";
                return estimate;
            }

            estimate.VulkanProbeSucceeded = sample.VulkanProbeSucceeded;
            estimate.GpuDeviceIndex = sample.SelectedGpuIndex;
            estimate.GpuDeviceName = sample.SelectedGpuName ?? string.Empty;
            estimate.Diagnostic = sample.Diagnostic ?? string.Empty;

            // 物理内存按可用量而非总量计算，避免用户同时运行其他程序时超额。
            if (sample.AvailablePhysicalMemoryBytes > 0)
            {
                double ramPixels = (sample.AvailablePhysicalMemoryBytes * RamUsableFactor)
                    / (RamBytesPerPixel * RamOverheadFactor);
                estimate.RamPixelBudget = ClampToLong(ramPixels);
            }

            // 只使用已经选定的、引擎实际要运行的 GPU 的设备本地堆；不可用时以可用物理内存预算。
            if (sample.VulkanProbeSucceeded && sample.SelectedGpuMemoryBytes > 0)
            {
                double gpuPixels = (sample.SelectedGpuMemoryBytes * GpuCapacityFactor)
                    / (GpuBytesPerPixel * GpuOverheadFactor);
                estimate.GpuPixelBudget = ClampToLong(gpuPixels);
            }

            // 取该 GPU 显存预算与可用 RAM 预算的较小值，这就是本次任务的动态上界。
            long minBudget = long.MaxValue;
            if (estimate.GpuPixelBudget > 0 && estimate.GpuPixelBudget < minBudget)
                minBudget = estimate.GpuPixelBudget;
            if (estimate.RamPixelBudget > 0 && estimate.RamPixelBudget < minBudget)
                minBudget = estimate.RamPixelBudget;

            if (minBudget != long.MaxValue && minBudget > 0)
            {
                estimate.MaxOutputPixels = minBudget;
                estimate.HasUsableBudget = true;
            }

            if (!estimate.HasUsableBudget)
                estimate.Diagnostic += " 没有可用的内存/显存读数。";
            else if (!estimate.VulkanProbeSucceeded)
                estimate.Diagnostic += " Vulkan 显存探测失败，按可用物理内存预算。";
            else
                estimate.Diagnostic += " GPU[" + estimate.GpuDeviceIndex + "] " + estimate.GpuDeviceName
                    + " 预算=" + estimate.GpuPixelBudget
                    + " px，RAM 预算=" + estimate.RamPixelBudget
                    + " px，取较小值=" + estimate.MaxOutputPixels + " px。";
            return estimate;
        }

        internal static ImageCapacityEstimate Estimate()
        {
            return Estimate(new SystemHardwareMemoryProbe().Read());
        }

        private static long ClampToLong(double value)
        {
            if (double.IsNaN(value) || value <= 0) return 0;
            if (value >= long.MaxValue) return long.MaxValue;
            return (long)Math.Floor(value);
        }
    }
}
