using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>一次硬件探测的字节读数；只读系统状态，不修改任何设置。</summary>
    internal sealed class HardwareMemorySample
    {
        internal long TotalPhysicalMemoryBytes;
        internal long AvailablePhysicalMemoryBytes;
        internal long SelectedGpuMemoryBytes;
        internal int SelectedGpuIndex = -1;
        internal string SelectedGpuName = string.Empty;
        internal bool VulkanProbeSucceeded;
        internal string Diagnostic = string.Empty;
    }

    /// <summary>硬件探测来源；测试可注入替身，生产实现读取 Win32/Vulkan。</summary>
    internal interface IHardwareMemoryProbe
    {
        HardwareMemorySample Read();
    }

    /// <summary>
    /// 通过 GlobalMemoryStatusEx 读可用物理内存，通过 Vulkan 枚举物理设备，
    /// 按与引擎一致的优先级选择独显（其次首个具备图形+计算队列的设备），
    /// 并读取该设备的 device-local 堆大小。估算与引擎实际都使用同一设备索引。
    /// </summary>
    internal sealed class SystemHardwareMemoryProbe : IHardwareMemoryProbe
    {
        public HardwareMemorySample Read()
        {
            var sample = new HardwareMemorySample();
            ReadRam(sample);

            // 引擎子进程会通过 VulkanGuard.Apply 设置该变量；探测期间在临时进程环境
            // 做同样设置，使探测枚举顺序与引擎一致，探测结束后恢复原值，不影响用户环境。
            string layerKey = "DISABLE_LAYER_AMD_SWITCHABLE_GRAPHICS_1";
            string previous = Environment.GetEnvironmentVariable(layerKey);
            try
            {
                if (previous == null)
                    Environment.SetEnvironmentVariable(layerKey, "1", EnvironmentVariableTarget.Process);
                ReadVulkan(sample);
            }
            finally
            {
                if (previous == null)
                    Environment.SetEnvironmentVariable(layerKey, null, EnvironmentVariableTarget.Process);
            }
            return sample;
        }

        private static void ReadRam(HardwareMemorySample sample)
        {
            try
            {
                var status = new MemoryStatusEx();
                status.dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));
                if (GlobalMemoryStatusEx(ref status))
                {
                    sample.TotalPhysicalMemoryBytes = (long)Math.Min(status.ullTotalPhys, (ulong)long.MaxValue);
                    sample.AvailablePhysicalMemoryBytes = (long)Math.Min(status.ullAvailPhys, (ulong)long.MaxValue);
                }
            }
            catch (Exception ex)
            {
                sample.Diagnostic += "RAM 探测失败：" + ex.Message + "。";
            }
        }

        private static void ReadVulkan(HardwareMemorySample sample)
        {
            IntPtr instance = IntPtr.Zero;
            IntPtr appInfo = IntPtr.Zero;
            try
            {
                appInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkApplicationInfo)));
                var app = new VkApplicationInfo
                {
                    sType = 0,
                    applicationVersion = 1,
                    engineVersion = 1,
                    apiVersion = (1u << 22) // Vulkan 1.0
                };
                Marshal.StructureToPtr(app, appInfo, false);
                var createInfo = new VkInstanceCreateInfo
                {
                    sType = 1,
                    pApplicationInfo = appInfo
                };

                int result = vkCreateInstance(ref createInfo, IntPtr.Zero, out instance);
                if (result != 0 || instance == IntPtr.Zero)
                {
                    sample.Diagnostic += "Vulkan 实例创建失败（" + result + "）。";
                    return;
                }

                uint deviceCount = 0;
                int enumResult = vkEnumeratePhysicalDevices(instance, ref deviceCount, null);
                if ((enumResult != 0 && enumResult != 5) || deviceCount == 0)
                {
                    sample.Diagnostic += "Vulkan 未找到物理设备（" + enumResult + "）。";
                    return;
                }

                var devices = new IntPtr[deviceCount];
                enumResult = vkEnumeratePhysicalDevices(instance, ref deviceCount, devices);
                if (enumResult != 0 && enumResult != 5)
                {
                    sample.Diagnostic += "Vulkan 设备列表读取失败（" + enumResult + "）。";
                    return;
                }

                int bestIndex = -1;
                int bestScore = int.MinValue;
                string bestName = string.Empty;
                long bestMemory = 0;

                for (int i = 0; i < deviceCount && i < devices.Length; i++)
                {
                    IntPtr properties = Marshal.AllocHGlobal(2048);
                    uint queueFamilyCount = 0;
                    IntPtr queueFamilies = IntPtr.Zero;
                    try
                    {
                        vkGetPhysicalDeviceProperties(devices[i], properties);
                        int deviceType = Marshal.ReadInt32(properties, 16);
                        string name = ReadFixedString(properties, 20, 256);

                        // 必须存在同时支持图形与计算的队列族，引擎才能在 GPU 上推理。
                        vkGetPhysicalDeviceQueueFamilyProperties(devices[i], ref queueFamilyCount, IntPtr.Zero);
                        bool hasGraphicsCompute = false;
                        if (queueFamilyCount > 0 && queueFamilyCount <= 64)
                        {
                            int familyBytes = (int)queueFamilyCount * 24;
                            queueFamilies = Marshal.AllocHGlobal(familyBytes);
                            vkGetPhysicalDeviceQueueFamilyProperties(devices[i], ref queueFamilyCount, queueFamilies);
                            for (int q = 0; q < queueFamilyCount; q++)
                            {
                                uint flags = (uint)Marshal.ReadInt32(queueFamilies, q * 24);
                                uint queues = (uint)Marshal.ReadInt32(queueFamilies, q * 24 + 4);
                                if ((flags & 3u) == 3u && queues > 0)
                                {
                                    hasGraphicsCompute = true;
                                    break;
                                }
                            }
                        }
                        if (!hasGraphicsCompute)
                            continue;

                        // 选择优先级：独显优先；同档按 Vulkan 枚举顺序靠前者优先。
                        int score = deviceType == 2 ? 30 : (deviceType == 1 ? 20 : 10);
                        if (score <= bestScore) continue;

                        long localHeap = ReadLargestDeviceLocalHeap(devices[i]);
                        if (localHeap <= 0) continue;

                        bestScore = score;
                        bestIndex = i;
                        bestName = name;
                        bestMemory = localHeap;
                    }
                    finally
                    {
                        if (queueFamilies != IntPtr.Zero) Marshal.FreeHGlobal(queueFamilies);
                        Marshal.FreeHGlobal(properties);
                    }
                }

                if (bestIndex >= 0 && bestMemory > 0)
                {
                    sample.SelectedGpuIndex = bestIndex;
                    sample.SelectedGpuName = bestName;
                    sample.SelectedGpuMemoryBytes = bestMemory;
                    sample.VulkanProbeSucceeded = true;
                    sample.Diagnostic += "Vulkan 选择 GPU[" + bestIndex + "] " + bestName
                        + "，device-local 最大堆=" + bestMemory + " bytes。";
                }
                else
                {
                    sample.Diagnostic += "Vulkan 未获得具备图形/计算队列的可用 GPU。";
                }
            }
            catch (Exception ex)
            {
                sample.Diagnostic += "Vulkan 探测异常：" + ex.GetType().Name + "：" + ex.Message + "。";
                sample.VulkanProbeSucceeded = false;
            }
            finally
            {
                if (appInfo != IntPtr.Zero) Marshal.FreeHGlobal(appInfo);
                if (instance != IntPtr.Zero) vkDestroyInstance(instance, IntPtr.Zero);
            }
        }

        private static long ReadLargestDeviceLocalHeap(IntPtr device)
        {
            IntPtr memory = Marshal.AllocHGlobal(1024);
            try
            {
                vkGetPhysicalDeviceMemoryProperties(device, memory);
                int heapCount = Marshal.ReadInt32(memory, 4 + 32 * 8);
                if (heapCount < 0) heapCount = 0;
                if (heapCount > 16) heapCount = 16;
                long largest = 0;
                for (int h = 0; h < heapCount; h++)
                {
                    int offset = 4 + 32 * 8 + 4 + h * 16;
                    ulong size = (ulong)Marshal.ReadInt64(memory, offset);
                    uint flags = (uint)Marshal.ReadInt32(memory, offset + 8);
                    if ((flags & 1u) != 0 && size > 0)
                    {
                        long heap = (long)Math.Min(size, (ulong)long.MaxValue);
                        if (heap > largest) largest = heap;
                    }
                }
                return largest;
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }

        private static string ReadFixedString(IntPtr address, int offset, int maxBytes)
        {
            var bytes = new byte[maxBytes];
            Marshal.Copy(IntPtr.Add(address, offset), bytes, 0, maxBytes);
            int length = 0;
            while (length < maxBytes && bytes[length] != 0) length++;
            return length == 0 ? string.Empty : Encoding.UTF8.GetString(bytes, 0, length);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatusEx
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VkApplicationInfo
        {
            public uint sType;
            public IntPtr pNext;
            public IntPtr pApplicationName;
            public uint applicationVersion;
            public IntPtr pEngineName;
            public uint engineVersion;
            public uint apiVersion;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VkInstanceCreateInfo
        {
            public uint sType;
            public IntPtr pNext;
            public uint flags;
            public IntPtr pApplicationInfo;
            public uint enabledLayerCount;
            public IntPtr ppEnabledLayerNames;
            public uint enabledExtensionCount;
            public IntPtr ppEnabledExtensionNames;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int vkCreateInstance(ref VkInstanceCreateInfo pCreateInfo, IntPtr pAllocator, out IntPtr pInstance);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void vkDestroyInstance(IntPtr instance, IntPtr pAllocator);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int vkEnumeratePhysicalDevices(IntPtr instance, ref uint pPhysicalDeviceCount, [Out] IntPtr[] pPhysicalDevices);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void vkGetPhysicalDeviceProperties(IntPtr physicalDevice, IntPtr pProperties);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void vkGetPhysicalDeviceMemoryProperties(IntPtr physicalDevice, IntPtr pMemoryProperties);

        [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void vkGetPhysicalDeviceQueueFamilyProperties(IntPtr physicalDevice, ref uint pQueueFamilyPropertyCount, IntPtr pQueueFamilyProperties);
    }
}
