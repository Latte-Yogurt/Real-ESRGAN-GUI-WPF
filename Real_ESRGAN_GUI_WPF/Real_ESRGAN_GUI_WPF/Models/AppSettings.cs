namespace Real_ESRGAN_GUI_WPF
{
    internal sealed class AppSettings
    {
        internal string Language { get; }
        internal UpscaleOptions Options { get; }

        internal AppSettings(string language, UpscaleOptions options)
        {
            Language = Localization.IsSupported(language) ? language : Localization.DetectDefaultLanguage();
            Options = options;
        }
    }
}
