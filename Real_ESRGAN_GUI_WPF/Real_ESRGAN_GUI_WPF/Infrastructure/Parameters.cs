using System;
using System.IO;
using System.Reflection;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 程序路径和兼容旧版调用方的公开属性。批次使用独立的选项与文件上下文。
    /// </summary>
    public static class Parameters
    {
        public static readonly string WorkPath =
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        public static readonly string ExtractPath =
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        public static readonly string XmlPath =
            Path.Combine(WorkPath, "Real_ESRGAN_GUI_WPF.xml");

        public static readonly string RealesrganFolderPath =
            Path.Combine(ExtractPath, "Real_ESRGAN_GUI");

        public static readonly string RealesrganPath =
            Path.Combine(RealesrganFolderPath, "realesrgan.exe");

        public static readonly string Vcomp140Path =
            Path.Combine(RealesrganFolderPath, "vcomp140.dll");

        public static readonly string Vcomp140dPath =
            Path.Combine(RealesrganFolderPath, "vcomp140d.dll");

        public static readonly string ModelsPath =
            Path.Combine(RealesrganFolderPath, "models");

        public static readonly string RealesrAnimeV3X2Bin =
            Path.Combine(ModelsPath, "realesr-animevideov3-x2.bin");
        public static readonly string RealesrAnimeV3X2Param =
            Path.Combine(ModelsPath, "realesr-animevideov3-x2.param");
        public static readonly string RealesrAnimeV3X3Bin =
            Path.Combine(ModelsPath, "realesr-animevideov3-x3.bin");
        public static readonly string RealesrAnimeV3X3Param =
            Path.Combine(ModelsPath, "realesr-animevideov3-x3.param");
        public static readonly string RealesrAnimeV3X4Bin =
            Path.Combine(ModelsPath, "realesr-animevideov3-x4.bin");
        public static readonly string RealesrAnimeV3X4Param =
            Path.Combine(ModelsPath, "realesr-animevideov3-x4.param");
        public static readonly string RealesrganX4PlusBin =
            Path.Combine(ModelsPath, "realesrgan-x4plus.bin");
        public static readonly string RealesrganX4PlusParam =
            Path.Combine(ModelsPath, "realesrgan-x4plus.param");
        public static readonly string RealesrganX4PlusAnimeBin =
            Path.Combine(ModelsPath, "realesrgan-x4plus-anime.bin");
        public static readonly string RealesrganX4PlusAnimeParam =
            Path.Combine(ModelsPath, "realesrgan-x4plus-anime.param");

        // 界面语言和供旧版调用方读取的选择快照
        public static string CurrentLanguage { get; set; } = "en-US";
        public static string Scale { get; set; } = UpscaleOptions.DefaultScale;
        public static string Model { get; set; } = UpscaleOptions.DefaultModel;
        public static string Extension { get; set; } = UpscaleOptions.DefaultExtension;

        // 公开兼容入口。不同文件不再通过这些属性传递显卡、预算和路径。
        public static int SelectedGpuIndex { get; set; } = -1;
        public static long OutputPixelLimit { get; set; }
        public static bool HasPermission { get; set; }
        public static bool IsCreatedNewFolder { get; set; }

        public static string FilePath { get; set; }
        public static string DirectoryPath { get; set; }
        public static string FileName { get; set; }
    }
}
