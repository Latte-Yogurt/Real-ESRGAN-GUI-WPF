using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 处理双显卡（核显 + 独显）机器上 Vulkan 物理设备枚举失败的问题。
    ///
    /// 现象：realesrgan-ncnn-vulkan 调用 vkEnumeratePhysicalDevices 时返回 VK_INCOMPLETE（5），
    ///       引擎随即打印 "invalid gpu device" 并以非零退出码结束，图像无法处理。
    ///
    /// 原因：AMD 显卡驱动自带的 VK_LAYER_AMD_switchable_graphics 图层与 NVIDIA 的 Vulkan ICD
    ///       同时生效时，会破坏物理设备枚举。只要同时能枚举到两块显卡就会触发，
    ///       所以之前能用、驱动或 Vulkan 运行时一更新就复现。
    ///
    /// 做法：只给引擎子进程注入环境变量，不改动系统设置。
    ///       第一步禁用 AMD 切换显卡图层；第二步若仍失败，只保留 NVIDIA 的 ICD 再试。
    /// </summary>
    public static class VulkanGuard
    {
        /// <summary>禁用 AMD 切换显卡图层的环境变量名，取自驱动自带清单的 disable_environment。</summary>
        internal const string DisableAmdLayer = "DISABLE_LAYER_AMD_SWITCHABLE_GRAPHICS_1";

        private const string DriverFiles = "VK_DRIVER_FILES";
        private const string IcdFilenames = "VK_ICD_FILENAMES";

        /// <summary>
        /// 给引擎子进程套上 Vulkan 兼容性环境变量。
        /// 用户自己显式设置过同名变量时保持原样，尊重用户的选择。
        /// </summary>
        public static void Apply(ProcessStartInfo startInfo)
        {
            if (startInfo == null) return;

            if (!startInfo.EnvironmentVariables.ContainsKey(DisableAmdLayer))
            {
                startInfo.EnvironmentVariables[DisableAmdLayer] = "1";
            }
        }

        /// <summary>
        /// 更激进的兜底：只保留 NVIDIA 的 Vulkan ICD，彻底排除 AMD 图层与 ICD 的干扰。
        /// 找不到 NVIDIA 的 ICD 路径时返回 false，表示这条路走不通。
        /// </summary>
        public static bool TryRestrictToNvidia(ProcessStartInfo startInfo)
        {
            if (startInfo == null || startInfo.EnvironmentVariables.ContainsKey(DriverFiles)
                || startInfo.EnvironmentVariables.ContainsKey(IcdFilenames)) return false;

            string icd;
            try
            {
                icd = FindNvidiaIcd();
            }
            catch
            {
                // 注册表不可读时无法确认 NVIDIA ICD，放弃这条兜底路径
                return false;
            }

            if (string.IsNullOrEmpty(icd)) return false;

            startInfo.EnvironmentVariables[DriverFiles] = icd;
            startInfo.EnvironmentVariables[IcdFilenames] = icd;
            Apply(startInfo);
            return true;
        }

        /// <summary>
        /// 从注册表里找 NVIDIA 64 位 ICD 清单路径。
        /// 优先取 Khronos 注册表下登记的驱动条目，找不到再退回显卡驱动类里的 VulkanDriverName。
        /// </summary>
        private static string FindNvidiaIcd()
        {
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Khronos\Vulkan\Drivers"))
            {
                if (key != null)
                {
                    string nvidiaIcd = FindNvidiaIcdInRegistryKey(key);
                    if (!string.IsNullOrEmpty(nvidiaIcd))
                        return nvidiaIcd;
                }
            }

            const string displayClass =
                @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(displayClass))
            {
                if (key == null) return null;

                foreach (string sub in key.GetSubKeyNames())
                {
                    using (RegistryKey subKey = key.OpenSubKey(sub))
                    {
                        if (subKey == null) continue;

                        string driver = subKey.GetValue("VulkanDriverName") as string;
                        if (string.IsNullOrEmpty(driver)) continue;
                        if (driver.IndexOf("nv-vk64", StringComparison.OrdinalIgnoreCase) < 0) continue;

                        driver = Environment.ExpandEnvironmentVariables(driver);
                        if (File.Exists(driver))
                            return driver;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 从 Khronos 驱动注册表键中挑选 NVIDIA 的 ICD 清单路径。
        /// 该键的项名（value name）是清单路径，项值是 DWORD 状态值，不能把项值当路径读取。
        /// </summary>
        internal static string FindNvidiaIcdInRegistryKey(RegistryKey key)
        {
            if (key == null) return null;

            foreach (string name in key.GetValueNames())
            {
                if (string.IsNullOrEmpty(name)
                    || name.IndexOf("nv-vk64", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                // Khronos 将非零 DWORD 标记为停用，不能把它重新指定给子进程。
                if (!(key.GetValue(name) is int status) || status != 0) continue;
                string path = Environment.ExpandEnvironmentVariables(name);
                if (File.Exists(path))
                    return path;
            }

            return null;
        }
    }
}
