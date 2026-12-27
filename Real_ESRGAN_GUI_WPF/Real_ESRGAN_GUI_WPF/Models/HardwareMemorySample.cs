namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>一次硬件探测的字节读数；只读系统状态，不修改任何设置。</summary>
    internal sealed class HardwareMemorySample
    {
        internal long AvailablePhysicalMemoryBytes;
        internal long SelectedGpuMemoryBytes;
        internal int SelectedGpuIndex = -1;
        internal bool VulkanProbeSucceeded;
        internal string Diagnostic = string.Empty;
    }
}
