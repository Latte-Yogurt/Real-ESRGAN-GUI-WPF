using System;
using System.Collections.Generic;
using System.Globalization;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>选项的唯一取值表。每次变更生成新快照，运行中的批次不会观察到后续选择。</summary>
    internal sealed class UpscaleOptions
    {
        internal const string DefaultModel = "realesrgan-x4plus";
        internal const string VideoModel = "realesr-animevideov3";
        internal const string DefaultExtension = "png";
        internal const string DefaultScale = "4";

        internal static readonly IList<string> Models = Array.AsReadOnly(
            new[] { DefaultModel, "realesrgan-x4plus-anime", VideoModel });
        internal static readonly IList<string> Extensions = Array.AsReadOnly(
            new[] { "jpg", DefaultExtension, "webp" });
        internal static readonly IList<string> AllScales = Array.AsReadOnly(new[] { "2", "3", DefaultScale });
        private static readonly IList<string> FixedScale = Array.AsReadOnly(new[] { DefaultScale });

        internal string Model { get; }
        internal string Scale { get; }
        internal string Extension { get; }
        internal int Factor => int.Parse(Scale, CultureInfo.InvariantCulture);
        internal IList<string> Scales => Model == VideoModel ? AllScales : FixedScale;

        internal UpscaleOptions(string model, string scale, string extension)
        {
            Model = Models.Contains(model) ? model : DefaultModel;
            Scale = Scales.Contains(scale) ? scale : DefaultScale;
            Extension = Extensions.Contains(extension) ? extension : DefaultExtension;
        }
    }
}
