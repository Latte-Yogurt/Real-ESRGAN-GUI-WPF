using System;
using System.IO;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>先完整写入同目录的临时文件。序列化或替换失败时，不截断原文件。</summary>
    internal static class AtomicFile
    {
        internal static void Write(string path, Action<Stream> write, string backup = null)
        {
            string target = Path.GetFullPath(path);
            string temporary = Path.Combine(Path.GetDirectoryName(target), Path.GetRandomFileName());
            bool created = false;
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    write(stream);
                    stream.Flush(true);
                }

                if (File.Exists(target))
                    File.Replace(temporary, target, backup);
                else
                    File.Move(temporary, target);
                created = false;
            }
            finally
            {
                if (created) File.Delete(temporary);
            }
        }
    }
}
