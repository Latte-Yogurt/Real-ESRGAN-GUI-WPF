using System;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF
{
    internal interface IBatchView
    {
        void SelectInput(string path, ImageCapacityEstimate capacity);
        void StartFile(string path, int number, int total);
        void SetProgress(int percent);
        Task ShowErrorAsync(Exception error);
    }
}
