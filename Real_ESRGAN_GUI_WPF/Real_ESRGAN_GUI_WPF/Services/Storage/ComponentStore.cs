using System;
using System.IO;
using System.Security;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>校验、修复指定目录中的内嵌组件。只在内存中缓存已逐字节校验的文件信息。</summary>
    internal sealed class ComponentStore
    {
        // 同一目录也可能由不同实例访问，检查和替换须在同一临界区内完成。
        private static readonly object Gate = new object();
        private readonly string _root;
        private readonly string _models;
        private readonly Component _engine;
        private readonly Component[] _components;

        internal ComponentStore(string root)
        {
            _root = Path.GetFullPath(root);
            string modelsName = Path.GetFileName(Parameters.ModelsPath);
            _models = Path.Combine(_root, modelsName);

            // 兼容路径只提供文件名。磁盘目标和资源名从同一份相对路径生成。
            Component Runtime(string path) => new Component(_root, Path.GetFileName(path));
            Component Model(string path) => new Component(_root, Path.Combine(modelsName, Path.GetFileName(path)));

            _engine = Runtime(Parameters.RealesrganPath);
            _components = new[]
            {
                _engine, Runtime(Parameters.Vcomp140Path), Runtime(Parameters.Vcomp140dPath),
                Model(Parameters.RealesrAnimeV3X2Bin), Model(Parameters.RealesrAnimeV3X2Param),
                Model(Parameters.RealesrAnimeV3X3Bin), Model(Parameters.RealesrAnimeV3X3Param),
                Model(Parameters.RealesrAnimeV3X4Bin), Model(Parameters.RealesrAnimeV3X4Param),
                Model(Parameters.RealesrganX4PlusBin), Model(Parameters.RealesrganX4PlusParam),
                Model(Parameters.RealesrganX4PlusAnimeBin), Model(Parameters.RealesrganX4PlusAnimeParam)
            };
        }

        internal string Root => _root;
        internal bool AllPresent() => Check(engineOnly: false);

        internal bool IsEngineCurrent() => Check(engineOnly: true);

        private bool Check(bool engineOnly)
        {
            lock (Gate)
            {
                try
                {
                    CheckDirectory(_root);
                    if (engineOnly) return _engine.IsCurrent(useCache: false);
                    CheckDirectory(_models);
                    foreach (var component in _components)
                        if (!component.IsCurrent(useCache: true)) return false;
                    return true;
                }
                catch (Exception ex) when (IsFileError(ex))
                {
                    return false;
                }
            }
        }

        internal void EnsureReady() => CheckAndRepair(useCache: true);

        internal void CheckAndRepair(bool useCache)
        {
            lock (Gate)
            {
                Directory.CreateDirectory(_root);
                CheckDirectory(_root);
                Directory.CreateDirectory(_models);
                CheckDirectory(_models);
                foreach (var component in _components)
                {
                    if (component.IsCurrent(useCache)) continue;
                    try { component.Repair(); }
                    catch (IOException)
                    {
                        // 另一实例可能先完成首次安装；仅在完整核验通过时接受其结果。
                        if (!component.IsCurrent(useCache: false)) throw;
                    }
                }
            }
        }

        private static void CheckDirectory(string path)
        {
            const FileAttributes mask = FileAttributes.Directory | FileAttributes.ReparsePoint;
            if ((File.GetAttributes(path) & mask) != FileAttributes.Directory)
                throw new UnauthorizedAccessException(path);
        }

        internal static bool IsFileError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException ||
            ex is ArgumentException || ex is NotSupportedException;

        private sealed class Component
        {
            private readonly string _path;
            private readonly string _resource;
            private FileInfo _verified;

            internal Component(string root, string relativeName)
            {
                _path = Path.Combine(root, relativeName);
                _resource = "Resources." + relativeName.Replace(Path.DirectorySeparatorChar, '.');
            }

            private Stream OpenResource()
            {
                var type = typeof(ComponentStore);
                var source = type.Assembly.GetManifestResourceStream(type, _resource)
                    ?? throw new FileNotFoundException(null, _resource);
                if (source.Length > 0) return source;

                // 打包异常时不得用空资源覆盖已有的引擎或模型。
                source.Dispose();
                throw new EndOfStreamException(_resource);
            }

            internal bool IsCurrent(bool useCache)
            {
                FileInfo previous = _verified;
                _verified = null;
                FileAttributes attributes;
                try { attributes = File.GetAttributes(_path); }
                catch (FileNotFoundException) { return false; }

                if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new UnauthorizedAccessException(_path);

                // 先持有只读共享句柄再取快照，避免把校验中的改写误记为已通过。
                using (var disk = File.OpenRead(_path))
                {
                    var current = new FileInfo(_path);
                    current.Refresh();
                    // 时间和长度只用于识别常见改写，不保证检出刻意保留元数据的修改。
                    bool unchanged = useCache && previous != null && current.Length == previous.Length
                        && current.LastWriteTimeUtc == previous.LastWriteTimeUtc
                        && current.CreationTimeUtc == previous.CreationTimeUtc;
                    if (!unchanged)
                    {
                        using (var source = OpenResource())
                        {
                            if (!SameContent(source, disk))
                            {
                                if (current.IsReadOnly) throw new UnauthorizedAccessException(_path);
                                return false;
                            }
                        }
                    }
                    _verified = current;
                    return true;
                }
            }

            internal void Repair()
            {
                using (var source = OpenResource())
                {
                    AtomicFile.Write(_path, output =>
                    {
                        source.CopyTo(output);
                        if (source.Position != source.Length) throw new EndOfStreamException(_resource);
                    });
                }
                if (!IsCurrent(useCache: false)) throw new IOException(_path);
            }
        }

        /// <summary>逐字节比较两个流的内容，允许单次读取量不同。</summary>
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
    }
}
