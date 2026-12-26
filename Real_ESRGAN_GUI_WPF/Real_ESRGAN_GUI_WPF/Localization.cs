using System.Collections.Generic;
using System.Globalization;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 界面文本。直接放在代码里，方便维护和查找。
    /// </summary>
    public static class Localization
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Texts =
            new Dictionary<string, Dictionary<string, string>>
        {
            {
                "zh-CN", new Dictionary<string, string>
                {
                    { "FileMenu",       "文件" },
                    { "FileOpen",       "打开" },
                    { "FileExit",       "退出" },
                    { "LanguageMenu",   "语言" },
                    { "LanguageSelect", "选择语言" },
                    { "AboutMenu",      "关于" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "放大倍数" },
                    { "Model",          "放大算法" },
                    { "Extension",      "生成格式" },
                    { "StatusReady",    "就绪..." },
                    { "StatusProcessing","已处理：{0}%" },
                    { "AboutTitle",     "关于 Real ESRGAN GUI" },
                    { "GithubPage",     "Github主页" },
                    { "License",        "许可证" },
                    { "Confirm",        "确定" },

                    { "ErrorTitle",     "错误" },
                    { "UnsupportedFile","不支持的文件格式。请提供 JPG、PNG 或 WEBP 文件。" },
                    { "ImageTooLarge",  "图片尺寸 {0}×{1}，按 {2}× 放大后约为 {3}×{4}（{5} 百万像素）。超过本机当前可用物理内存与所选 GPU 专用显存计算出的动态上界 {6} 百万像素，继续运行可能因显存或内存不足而崩溃。请先缩小或裁剪原图后重试。" },
                    { "HardwareMemoryUnavailable", "无法读取本机可用的内存或显存：{0} 当前任务不会启动引擎；请检查图形驱动或 Vulkan 运行库后重试。" },
                    { "EngineCrashed",  "Real-ESRGAN 引擎异常退出（退出码 {0}，0xC0000005 访问冲突）。常见原因是输入/输出图片过大导致显存或内存不足，或显卡驱动异常。请先缩小或裁剪图片，或改用支持较低倍数的模型后重试；如仍失败，请更新显卡驱动。" },
                    { "PermissionDenied","应用程序没有在 {0} 内运行的权限，错误为: {1}" },
                    { "ComponentsMissing","程序工作路径下 Real ESRGAN 组件不完整，无法启动处理流程。" },
                    { "ResourceMissing","没有找到资源: {0}" },
                    { "FolderCreateFailed","创建目标文件夹时出错，错误为: {0}" },
                    { "GenericError",   "出现错误: {0}" },
                }
            },
            {
                "zh-TW", new Dictionary<string, string>
                {
                    { "FileMenu",       "文件" },
                    { "FileOpen",       "打開" },
                    { "FileExit",       "退出" },
                    { "LanguageMenu",   "語言" },
                    { "LanguageSelect", "選擇語言" },
                    { "AboutMenu",      "關於" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "放大倍數" },
                    { "Model",          "放大算法" },
                    { "Extension",      "生成格式" },
                    { "StatusReady",    "就緒..." },
                    { "StatusProcessing","已處理：{0}%" },
                    { "AboutTitle",     "關於 Real ESRGAN GUI" },
                    { "GithubPage",     "Github主頁" },
                    { "License",        "許可證" },
                    { "Confirm",        "確定" },

                    { "ErrorTitle",     "錯誤" },
                    { "UnsupportedFile","不支持的文件格式。請提供 JPG、PNG 或 WEBP 文件。" },
                    { "ImageTooLarge",  "圖片尺寸 {0}×{1}，按 {2}× 放大後約為 {3}×{4}（{5} 百萬像素）。超過本機目前可用實體記憶體與所選 GPU 專用顯示記憶體計算出的動態上界 {6} 百萬像素，繼續執行可能因顯示記憶體或記憶體不足而崩潰。請先縮小或裁切原圖後重試。" },
                    { "HardwareMemoryUnavailable", "無法讀取本機可用的記憶體或顯示記憶體：{0} 目前工作不會啟動引擎；請檢查顯示卡驅動程式或 Vulkan 執行階段後重試。" },
                    { "EngineCrashed",  "Real-ESRGAN 引擎異常退出（退出碼 {0}，0xC0000005 存取衝突）。常見原因是輸入/輸出圖片過大導致顯示記憶體或記憶體不足，或顯示卡驅動程式異常。請先縮小或裁切圖片，或改用支援較低倍數的模型後重試；如仍失敗，請更新顯示卡驅動程式。" },
                    { "PermissionDenied","應用程式沒有在 {0} 内運行的權限，錯誤為: {1}" },
                    { "ComponentsMissing","程式工作路徑下 Real ESRGAN 組件不完整，無法啓動處理流程。" },
                    { "ResourceMissing","沒有找到資源: {0}" },
                    { "FolderCreateFailed","創建目標文件夾時出錯，錯誤為: {0}" },
                    { "GenericError",   "出現錯誤: {0}" },
                }
            },
            {
                "en-US", new Dictionary<string, string>
                {
                    { "FileMenu",       "File" },
                    { "FileOpen",       "Open" },
                    { "FileExit",       "Exit" },
                    { "LanguageMenu",   "Language" },
                    { "LanguageSelect", "Select Language" },
                    { "AboutMenu",      "About" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "Scale" },
                    { "Model",          "Model" },
                    { "Extension",      "Extension" },
                    { "StatusReady",    "Ready..." },
                    { "StatusProcessing","Processed: {0}%" },
                    { "AboutTitle",     "About Real ESRGAN GUI" },
                    { "GithubPage",     "Github Page" },
                    { "License",        "License" },
                    { "Confirm",        "OK" },

                    { "ErrorTitle",     "Error" },
                    { "UnsupportedFile","Unsupported file format. Please provide JPG, PNG, or WEBP files." },
                    { "ImageTooLarge",  "Image size {0}×{1} at {2}× would produce about {3}×{4} ({5} megapixels), above the dynamic limit of {6} megapixels calculated from available physical memory and the selected GPU's dedicated VRAM. Resize or crop the source image before retrying." },
                    { "HardwareMemoryUnavailable", "Could not read available memory or video memory on this machine: {0} The task did not start the engine; check the graphics driver or Vulkan runtime and try again." },
                    { "EngineCrashed",  "The Real-ESRGAN engine terminated unexpectedly (exit code {0}, 0xC0000005 access violation). This usually means the input/output image is too large for available video or system memory, or the graphics driver failed. Resize or crop the image, or use a model with a lower scale, then try again; if it still fails, update the graphics driver." },
                    { "PermissionDenied","Permission denied to run the application in {0}, error message is: {1}" },
                    { "ComponentsMissing","The Real ESRGAN components in the working directory are incomplete." },
                    { "ResourceMissing","Resource not found: {0}" },
                    { "FolderCreateFailed","Failed to create target folder: {0}" },
                    { "GenericError",   "An error occurred: {0}" },
                }
            },
        };

        private static readonly HashSet<string> SupportedLanguages = new HashSet<string>
        {
            "zh-CN", "zh-TW", "en-US"
        };

        /// <summary>根据当前语言取字符串，找不到就退回英文。</summary>
        public static string Get(string key)
        {
            if (Texts.TryGetValue(Parameters.CurrentLanguage, out var dict) &&
                dict.TryGetValue(key, out var value))
            {
                return value;
            }

            if (Texts["en-US"].TryGetValue(key, out var fallback))
            {
                return fallback;
            }

            return key;
        }

        /// <summary>判断系统语言是否被支持，不支持时返回英文。</summary>
        public static string DetectDefaultLanguage()
        {
            var name = CultureInfo.CurrentUICulture.Name;
            return SupportedLanguages.Contains(name) ? name : "en-US";
        }

        public static bool IsSupported(string language)
        {
            return !string.IsNullOrEmpty(language) && SupportedLanguages.Contains(language);
        }
    }
}
