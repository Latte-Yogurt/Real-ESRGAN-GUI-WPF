using System;
using System.IO;
using System.Xml;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>保留原有单键访问入口。应用本身通过 ConfigurationStore 一次读写整个快照。</summary>
    public static class ConfigManager
    {
        public static void EnsureValid(string path) => Apply(path, store => store.Load());
        public static void CreateDefault(string path) => Apply(path, store => store.Reset());
        public static void Update(string path, string key, string value) => Apply(path, store => store.Update(key, value));

        private static void Apply(string path, Action<ConfigurationStore> action)
        {
            try { action(new ConfigurationStore(path)); }
            catch (Exception ex)
            {
                MessageService.ShowError(string.Format(Localization.Get("GenericError"), ex.Message));
            }
        }

        public static string GetLanguage(string path)
        {
            var language = ReadNode(path, "Language");
            return Localization.IsSupported(language) ? language : Localization.DetectDefaultLanguage();
        }

        public static string GetScale(string path)
        {
            var scale = ReadNode(path, "Scale");
            return UpscaleOptions.AllScales.Contains(scale) ? scale : UpscaleOptions.DefaultScale;
        }

        public static string GetModel(string path)
        {
            var model = ReadNode(path, "Model");
            return UpscaleOptions.Models.Contains(model) ? model : UpscaleOptions.DefaultModel;
        }

        public static string GetExtension(string path)
        {
            var extension = ReadNode(path, "Extension");
            return UpscaleOptions.Extensions.Contains(extension) ? extension : UpscaleOptions.DefaultExtension;
        }

        private static string ReadNode(string path, string key)
        {
            try { return (string)ConfigurationStore.ReadDocument(path).Root.Element(key); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is XmlException || ex is ArgumentException || ex is NotSupportedException ||
                ex is System.Security.SecurityException)
            {
                return null;
            }
        }
    }
}
