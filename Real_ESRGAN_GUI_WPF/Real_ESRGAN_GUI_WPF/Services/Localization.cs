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
                    { "OpenImages", "打开图片" },
                    { "DropHint", "或拖放到这里 · JPG、PNG、WebP" },
                    { "FixedScale", "当前模型仅支持 4×。选择 realesr-animevideov3 可用 2× 和 3×。" },
                    { "Close", "关闭" },
                    { "ImageFiles", "图片文件" },
                    { "LanguageMenu",   "语言" },
                    { "LanguageSelect", "选择语言" },
                    { "AboutMenu",      "关于" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "放大倍数" },
                    { "Model",          "放大模型" },
                    { "Extension",      "输出格式" },
                    { "ProcessWindowTitle", "正在处理" },
                    { "ProcessWaiting", "正在准备处理..." },
                    { "ProcessFileStatus","第 {0} / {1} 张  ·  {2}" },
                    { "ProcessCancelling","正在取消..." },
                    { "CancelTaskButton","取消" },
                    { "Minimize",       "最小化" },
                    { "AboutTitle",     "关于 Real ESRGAN GUI" },
                    { "GithubPage",     "GitHub 主页" },
                    { "License",        "许可证" },
                    { "Confirm",        "确定" },

                    { "ErrorTitle",     "错误" },
                    { "WarningTitle",   "警告" },
                    { "InfoTitle",      "提示" },
                    { "UnsupportedFile","不支持的文件格式。请提供 JPG、PNG 或 WEBP 文件。" },
                    { "ImageTooLarge",  "图片尺寸 {0}×{1}，按 {2}× 放大后约为 {3}×{4}（{5} 百万像素）。超过本机当前可用物理内存与所选 GPU 专用显存计算出的动态上界 {6} 百万像素，继续运行可能因显存或内存不足而崩溃。请先缩小或裁剪原图后重试。" },
                    { "HardwareMemoryUnavailable", "无法读取本机可用的内存或显存：{0} 当前任务不会启动引擎；请检查图形驱动或 Vulkan 运行库后重试。" },
                    { "InputMissing", "找不到输入文件或无法访问：{0}" },
                    { "EngineFailed", "Real-ESRGAN 执行失败（退出码 {0}）：{1}" },
                    { "NoOutput", "Real-ESRGAN 没有生成有效的输出文件：{0}" },
                    { "DiscardSettings", "配置保存失败：{0}。是否放弃更改并退出？" },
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
                    { "OpenImages", "開啟圖片" },
                    { "DropHint", "或拖放到這裡 · JPG、PNG、WebP" },
                    { "FixedScale", "目前模型僅支援 4×。選擇 realesr-animevideov3 可用 2× 和 3×。" },
                    { "Close", "關閉" },
                    { "ImageFiles", "圖片檔案" },
                    { "LanguageMenu",   "語言" },
                    { "LanguageSelect", "選擇語言" },
                    { "AboutMenu",      "關於" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "放大倍數" },
                    { "Model",          "放大模型" },
                    { "Extension",      "輸出格式" },
                    { "ProcessWindowTitle", "正在處理" },
                    { "ProcessWaiting", "正在準備處理..." },
                    { "ProcessFileStatus","第 {0} / {1} 張  ·  {2}" },
                    { "ProcessCancelling","正在取消..." },
                    { "CancelTaskButton","取消" },
                    { "Minimize",       "最小化" },
                    { "AboutTitle",     "關於 Real ESRGAN GUI" },
                    { "GithubPage",     "GitHub 主頁" },
                    { "License",        "許可證" },
                    { "Confirm",        "確定" },

                    { "ErrorTitle",     "錯誤" },
                    { "WarningTitle",   "警告" },
                    { "InfoTitle",      "提示" },
                    { "UnsupportedFile","不支持的文件格式。請提供 JPG、PNG 或 WEBP 文件。" },
                    { "ImageTooLarge",  "圖片尺寸 {0}×{1}，按 {2}× 放大後約為 {3}×{4}（{5} 百萬像素）。超過本機目前可用實體記憶體與所選 GPU 專用顯示記憶體計算出的動態上界 {6} 百萬像素，繼續執行可能因顯示記憶體或記憶體不足而崩潰。請先縮小或裁切原圖後重試。" },
                    { "HardwareMemoryUnavailable", "無法讀取本機可用的記憶體或顯示記憶體：{0} 目前工作不會啟動引擎；請檢查顯示卡驅動程式或 Vulkan 執行階段後重試。" },
                    { "InputMissing", "找不到輸入檔案或無法存取：{0}" },
                    { "EngineFailed", "Real-ESRGAN 執行失敗（退出碼 {0}）：{1}" },
                    { "NoOutput", "Real-ESRGAN 沒有產生有效的輸出檔案：{0}" },
                    { "DiscardSettings", "設定儲存失敗：{0}。是否放棄變更並退出？" },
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
                    { "OpenImages", "Open images" },
                    { "DropHint", "Or drop here · JPG, PNG, WebP" },
                    { "FixedScale", "This model only supports 4×. Select realesr-animevideov3 for 2× or 3×." },
                    { "Close", "Close" },
                    { "ImageFiles", "Image files" },
                    { "LanguageMenu",   "Language" },
                    { "LanguageSelect", "Select Language" },
                    { "AboutMenu",      "About" },
                    { "AboutItem",      "Real ESRGAN GUI" },
                    { "Scale",          "Scale" },
                    { "Model",          "Model" },
                    { "Extension",      "Format" },
                    { "ProcessWindowTitle", "Processing" },
                    { "ProcessWaiting", "Preparing to process..." },
                    { "ProcessFileStatus","Image {0} of {1}  ·  {2}" },
                    { "ProcessCancelling","Cancelling..." },
                    { "CancelTaskButton","Cancel" },
                    { "Minimize",       "Minimize" },
                    { "AboutTitle",     "About Real ESRGAN GUI" },
                    { "GithubPage",     "GitHub" },
                    { "License",        "License" },
                    { "Confirm",        "OK" },

                    { "ErrorTitle",     "Error" },
                    { "WarningTitle",   "Warning" },
                    { "InfoTitle",      "Info" },
                    { "UnsupportedFile","Unsupported file format. Please provide JPG, PNG, or WEBP files." },
                    { "ImageTooLarge",  "Image size {0}×{1} at {2}× would produce about {3}×{4} ({5} megapixels), above the dynamic limit of {6} megapixels calculated from available physical memory and the selected GPU's dedicated VRAM. Resize or crop the source image before retrying." },
                    { "HardwareMemoryUnavailable", "Could not read available memory or video memory on this machine: {0} The task did not start the engine; check the graphics driver or Vulkan runtime and try again." },
                    { "InputMissing", "Input file is missing or inaccessible: {0}" },
                    { "EngineFailed", "Real-ESRGAN failed (exit code {0}): {1}" },
                    { "NoOutput", "Real-ESRGAN did not produce a non-empty output: {0}" },
                    { "DiscardSettings", "Could not save settings: {0}. Discard changes and exit?" },
                    { "EngineCrashed",  "The Real-ESRGAN engine terminated unexpectedly (exit code {0}, 0xC0000005 access violation). This usually means the input/output image is too large for available video or system memory, or the graphics driver failed. Resize or crop the image, or use a model with a lower scale, then try again; if it still fails, update the graphics driver." },
                    { "PermissionDenied","Permission denied to run the application in {0}, error message is: {1}" },
                    { "ComponentsMissing","The Real ESRGAN components in the working directory are incomplete." },
                    { "ResourceMissing","Resource not found: {0}" },
                    { "FolderCreateFailed","Failed to create target folder: {0}" },
                    { "GenericError",   "An error occurred: {0}" },
                }
            },
        };

        /// <summary>根据当前语言取字符串，找不到就退回英文。</summary>
        public static string Get(string key)
        {
            if (key == null) return string.Empty;
            if (Texts.TryGetValue(Parameters.CurrentLanguage ?? "en-US", out var dict) &&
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
            return IsSupported(name) ? name : "en-US";
        }

        public static bool IsSupported(string language)
        {
            return !string.IsNullOrEmpty(language) && Texts.ContainsKey(language);
        }
    }
}
