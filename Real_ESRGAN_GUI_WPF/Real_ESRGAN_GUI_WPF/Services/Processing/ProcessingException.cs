using System;

namespace Real_ESRGAN_GUI_WPF
{
    internal sealed class ProcessingException : Exception
    {
        internal object[] Arguments { get; }

        internal ProcessingException(string key, params object[] arguments) : base(key)
        {
            Arguments = arguments;
        }
    }
}
