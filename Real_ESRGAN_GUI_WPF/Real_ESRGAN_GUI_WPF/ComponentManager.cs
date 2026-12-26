using System;
using System.IO;
using System.Reflection;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 负责把内嵌的 Real-ESRGAN 运行组件解压到本地目录，并在启动时检查是否齐全。
    /// </summary>
    public static class ComponentManager
    {
        // 首次验证通过后缓存结果；文件仍在时后续调用无需重复读取约 130 MB 内容
        private static bool _allPresentVerified;

        public static bool CheckPathWritable(string path, out Exception error)
        {
            error = null;
            var probe = Path.Combine(path, "~test_" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                using (var fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
                using (var fs = new FileStream(probe, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    fs.ReadByte();
                }
                return true;
            }
            catch (UnauthorizedAccessException ex) { error = ex; return false; }
            catch (Exception ex) { error = ex; return false; }
            finally
            {
                try { if (File.Exists(probe)) File.Delete(probe); }
                catch { /* 清不掉也无所谓，反正只是临时文件 */ }
            }
        }

        public static bool AllPresent()
        {
            bool filesExist = File.Exists(Parameters.RealesrganPath)
                && File.Exists(Parameters.Vcomp140Path)
                && File.Exists(Parameters.Vcomp140dPath)
                && Directory.Exists(Parameters.ModelsPath)
                && File.Exists(Parameters.RealesrAnimeV3X2Bin)
                && File.Exists(Parameters.RealesrAnimeV3X2Param)
                && File.Exists(Parameters.RealesrAnimeV3X3Bin)
                && File.Exists(Parameters.RealesrAnimeV3X3Param)
                && File.Exists(Parameters.RealesrAnimeV3X4Bin)
                && File.Exists(Parameters.RealesrAnimeV3X4Param)
                && File.Exists(Parameters.RealesrganX4PlusBin)
                && File.Exists(Parameters.RealesrganX4PlusParam)
                && File.Exists(Parameters.RealesrganX4PlusAnimeBin)
                && File.Exists(Parameters.RealesrganX4PlusAnimeParam);

            if (!filesExist)
            {
                _allPresentVerified = false;
                return false;
            }

            if (_allPresentVerified) return true;

            _allPresentVerified = AllComponentsCurrent();
            return _allPresentVerified;
        }

        /// <summary>
        /// 本地引擎是否与程序内嵌的那一份一致。
        /// 不一致说明程序升级过而本地还留着旧版本，需要重新解压。
        /// </summary>
        public static bool IsEngineCurrent()
        {
            return IsComponentCurrent(Parameters.RealesrganPath,
                "Real_ESRGAN_GUI_WPF.Resources.realesrgan.exe");
        }

        /// <summary>逐个核对所有缓存组件，缺失或任意字节不同都视为需要重新解压。</summary>
        private static bool AllComponentsCurrent()
        {
            return IsComponentCurrent(Parameters.RealesrganPath,
                       "Real_ESRGAN_GUI_WPF.Resources.realesrgan.exe")
                && IsComponentCurrent(Parameters.Vcomp140Path,
                       "Real_ESRGAN_GUI_WPF.Resources.vcomp140.dll")
                && IsComponentCurrent(Parameters.Vcomp140dPath,
                       "Real_ESRGAN_GUI_WPF.Resources.vcomp140d.dll")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X2Bin,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x2.bin")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X2Param,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x2.param")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X3Bin,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x3.bin")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X3Param,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x3.param")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X4Bin,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x4.bin")
                && IsComponentCurrent(Parameters.RealesrAnimeV3X4Param,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x4.param")
                && IsComponentCurrent(Parameters.RealesrganX4PlusBin,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus.bin")
                && IsComponentCurrent(Parameters.RealesrganX4PlusParam,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus.param")
                && IsComponentCurrent(Parameters.RealesrganX4PlusAnimeBin,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus-anime.bin")
                && IsComponentCurrent(Parameters.RealesrganX4PlusAnimeParam,
                       "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus-anime.param");
        }

        private static bool IsComponentCurrent(string targetPath, string resourceName)
        {
            try
            {
                if (!File.Exists(targetPath)) return false;

                using (var embedded = OpenEmbeddedStream(resourceName))
                {
                    if (embedded == null) return false;

                    using (var onDisk = new FileStream(targetPath, FileMode.Open,
                                                       FileAccess.Read, FileShare.Read))
                    {
                        return SameContent(embedded, onDisk);
                    }
                }
            }
            catch
            {
                // 读取失败时按不一致处理，让解压流程尝试恢复
                return false;
            }
        }

        public static void ExtractAll()
        {
            _allPresentVerified = false;

            if (!Directory.Exists(Parameters.RealesrganFolderPath))
            {
                Parameters.IsCreatedNewFolder = CreateFolder(Parameters.RealesrganFolderPath);
            }

            if (!Directory.Exists(Parameters.RealesrganFolderPath))
                return;

            ExtractIfOutdated(Parameters.RealesrganPath,
                "Real_ESRGAN_GUI_WPF.Resources.realesrgan.exe");
            ExtractIfOutdated(Parameters.Vcomp140Path,
                "Real_ESRGAN_GUI_WPF.Resources.vcomp140.dll");
            ExtractIfOutdated(Parameters.Vcomp140dPath,
                "Real_ESRGAN_GUI_WPF.Resources.vcomp140d.dll");

            if (!Directory.Exists(Parameters.ModelsPath))
            {
                Parameters.IsCreatedNewFolder = CreateFolder(Parameters.ModelsPath);
            }

            if (!Directory.Exists(Parameters.ModelsPath))
                return;

            FixFolderAttributes(Parameters.ModelsPath);

            ExtractIfOutdated(Parameters.RealesrAnimeV3X2Bin,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x2.bin");
            ExtractIfOutdated(Parameters.RealesrAnimeV3X2Param,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x2.param");
            ExtractIfOutdated(Parameters.RealesrAnimeV3X3Bin,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x3.bin");
            ExtractIfOutdated(Parameters.RealesrAnimeV3X3Param,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x3.param");
            ExtractIfOutdated(Parameters.RealesrAnimeV3X4Bin,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x4.bin");
            ExtractIfOutdated(Parameters.RealesrAnimeV3X4Param,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesr-animevideov3-x4.param");
            ExtractIfOutdated(Parameters.RealesrganX4PlusBin,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus.bin");
            ExtractIfOutdated(Parameters.RealesrganX4PlusParam,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus.param");
            ExtractIfOutdated(Parameters.RealesrganX4PlusAnimeBin,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus-anime.bin");
            ExtractIfOutdated(Parameters.RealesrganX4PlusAnimeParam,
                "Real_ESRGAN_GUI_WPF.Resources.models.realesrgan-x4plus-anime.param");

            _allPresentVerified = false;
        }

        /// <summary>
        /// 组件版本变了就覆盖重装。
        ///
        /// 旧的 ExtractIfMissing 只在文件缺失时才解压，升级程序后本地那份旧引擎
        /// 仍然会被继续使用，bug 改不掉。这里按内容判断，版本不同就重新解压。
        /// </summary>
        private static void ExtractIfOutdated(string targetPath, string resourceName)
        {
            try
            {
                if (File.Exists(targetPath) && IsComponentCurrent(targetPath, resourceName))
                    return;

                ExtractResource(resourceName, targetPath);
            }
            catch
            {
                // 覆盖失败时保持原样，调用方稍后通过 AllPresent 报告组件仍不完整
            }
        }

        /// <summary>逐字节比较两个流的内容。</summary>
        private static bool SameContent(Stream a, Stream b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;

            byte[] bufferA = new byte[81920];
            byte[] bufferB = new byte[81920];
            while (true)
            {
                int readA = a.Read(bufferA, 0, bufferA.Length);
                if (readA == 0) return b.ReadByte() == -1;

                int totalReadB = 0;
                while (totalReadB < readA)
                {
                    int readB = b.Read(bufferB, totalReadB, readA - totalReadB);
                    if (readB == 0) return false;
                    totalReadB += readB;
                }

                for (int i = 0; i < readA; i++)
                {
                    if (bufferA[i] != bufferB[i]) return false;
                }
            }
        }

        private static bool CreateFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                return true;
            }
            catch (Exception ex)
            {
                ShowMessage(string.Format(Localization.Get("FolderCreateFailed"), ex.Message),
                            Localization.Get("ErrorTitle"),
                            System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        private static void FixFolderAttributes(string path)
        {
            var di = new DirectoryInfo(path);
            if (!di.Exists) return;

            if ((di.Attributes & FileAttributes.Hidden) == FileAttributes.Hidden)
                di.Attributes = FileAttributes.Normal;
            if ((di.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                di.Attributes = FileAttributes.Normal;
        }

        /// <summary>打开程序内嵌资源流。</summary>
        private static Stream OpenEmbeddedStream(string resourceName)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        }

        private static void ExtractResource(string resourceName, string outputPath)
        {
            using (var source = OpenEmbeddedStream(resourceName))
            {
                if (source == null)
                {
                    ShowMessage(string.Format(Localization.Get("ResourceMissing"), resourceName),
                                Localization.Get("ErrorTitle"),
                                System.Windows.MessageBoxImage.Error);
                    return;
                }

                using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                {
                    source.CopyTo(fs);
                }
            }
        }

        private static void ShowMessage(string message, string title,
                                        System.Windows.MessageBoxImage icon)
        {
            System.Windows.MessageBox.Show(message, title,
                System.Windows.MessageBoxButton.OK, icon);
        }
    }
}
