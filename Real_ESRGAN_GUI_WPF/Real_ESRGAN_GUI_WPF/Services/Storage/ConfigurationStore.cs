using System;
using System.IO;
using System.Diagnostics;
using System.Xml;
using System.Xml.Linq;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>XML 存储只处理配置的直接子节点。未知扩展、注释和嵌套数据保留。</summary>
    internal sealed class ConfigurationStore
    {
        private static readonly string[] LayoutKeys = { "LocationX", "LocationY", "ScreenWidth", "ScreenHeight" };
        private readonly string _path;

        internal ConfigurationStore(string path)
        {
            _path = Path.GetFullPath(path);
        }

        internal AppSettings Load()
        {
            var doc = ReadOrDefault(out bool changed, out string backup);
            XElement root = doc.Root;
            if (changed) Write(doc, backup);
            else if (RemoveLayout(root))
            {
                // 可读的旧配置不应因可延期的布局清理失败而阻止启动。
                try { Write(doc, null); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Trace.TraceWarning("延后清理旧布局：{0}", ex.Message);
                }
            }
            return new AppSettings((string)root.Element("Language"), new UpscaleOptions(
                (string)root.Element("Model"), (string)root.Element("Scale"), (string)root.Element("Extension")));
        }

        private static bool RemoveLayout(XElement root)
        {
            bool removed = false;
            foreach (string key in LayoutKeys)
            {
                if (root.Element(key) == null) continue;
                root.Elements(key).Remove();
                removed = true;
            }
            return removed;
        }

        internal void Save(AppSettings settings)
        {
            var doc = ReadOrDefault(out _, out string backup);
            RemoveLayout(doc.Root);
            SetValues(doc.Root, settings);
            Write(doc, backup);
        }

        internal void Update(string key, string value)
        {
            var doc = ReadOrDefault(out _, out string backup);
            doc.Root.SetElementValue(key, value ?? string.Empty);
            Write(doc, backup);
        }

        internal void Reset() => Write(DefaultDocument(), null);

        private static void SetValues(XElement root, AppSettings settings)
        {
            root.SetElementValue("Language", settings.Language);
            root.SetElementValue("Scale", settings.Options.Scale);
            root.SetElementValue("Model", settings.Options.Model);
            root.SetElementValue("Extension", settings.Options.Extension);
        }

        private static XDocument DefaultDocument()
        {
            var root = new XElement("Configuration");
            SetValues(root, new AppSettings(null, new UpscaleOptions(null, null, null)));
            return new XDocument(root);
        }

        private XDocument ReadOrDefault(out bool changed, out string backup)
        {
            backup = null;
            changed = true;
            try
            {
                var doc = ReadDocument(_path);
                if (doc.Root.Name != "Configuration")
                    throw new InvalidDataException("Expected <Configuration>: " + _path);
                changed = false;
                return doc;
            }
            catch (FileNotFoundException) { return DefaultDocument(); }
            catch (Exception ex) when (ex is XmlException || ex is InvalidDataException)
            {
                // 仅格式损坏时重建并留存原件；共享冲突、权限或磁盘异常不等于配置损坏。
                backup = _path + ".broken-" + Guid.NewGuid().ToString("N") + ".bak";
                return DefaultDocument();
            }
        }

        internal static XDocument ReadDocument(string path)
        {
            using (var input = File.OpenRead(path))
            using (var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                return XDocument.Load(reader);
        }

        private void Write(XDocument document, string backup)
        {
            AtomicFile.Write(_path, stream => document.Save(stream), backup);
        }
    }
}
