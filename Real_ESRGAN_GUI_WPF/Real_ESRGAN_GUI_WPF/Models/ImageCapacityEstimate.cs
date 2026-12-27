namespace Real_ESRGAN_GUI_WPF
{
    internal sealed class ImageCapacityEstimate
    {
        internal long MaxOutputPixels { get; }
        internal bool HasUsableBudget => MaxOutputPixels > 0;
        internal int GpuDeviceIndex { get; }
        internal string Diagnostic { get; }

        internal ImageCapacityEstimate(long pixels, int gpu, string diagnostic)
        {
            MaxOutputPixels = pixels;
            GpuDeviceIndex = gpu;
            Diagnostic = diagnostic;
        }
    }
}
