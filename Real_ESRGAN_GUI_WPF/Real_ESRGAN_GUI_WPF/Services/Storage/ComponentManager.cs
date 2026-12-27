using System;
using System.IO;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>保留旧版组件入口。主流程直接使用 Default.EnsureReady，以便报告具体错误。</summary>
    public static class ComponentManager
    {
        internal static ComponentStore Default { get; } = new ComponentStore(Parameters.RealesrganFolderPath);

        public static bool CheckPathWritable(string path, out Exception error)
        {
            error = null;
            try
            {
                string probe = Path.Combine(Path.GetFullPath(path), "~test_" + Guid.NewGuid().ToString("N") + ".tmp");
                // 只删除本次成功创建的文件，不按路径重新打开或删除可能已被替换的文件。
                using (var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.ReadWrite,
                                                   FileShare.None, 4096, FileOptions.DeleteOnClose))
                {
                    stream.WriteByte(0);
                    stream.Position = 0;
                    if (stream.ReadByte() != 0) throw new IOException(probe);
                }
                return true;
            }
            catch (Exception ex) when (ComponentStore.IsFileError(ex))
            {
                error = ex;
                return false;
            }
        }

        public static bool AllPresent() => Default.AllPresent();

        public static bool IsEngineCurrent() => Default.IsEngineCurrent();

        public static void ExtractAll()
        {
            bool creatingFolder = !Directory.Exists(Parameters.ModelsPath);
            try
            {
                // 旧入口显式解压时仍强制核对全部字节，不依赖缓存。
                Default.CheckAndRepair(useCache: false);
            }
            catch (Exception ex) when (ComponentStore.IsFileError(ex))
            {
                // 旧调用方用 AllPresent 查询结果，不向其抛出文件操作异常。
            }
            if (creatingFolder) Parameters.IsCreatedNewFolder = Directory.Exists(Parameters.ModelsPath);
        }
    }
}
