using System;
using System.Threading;
using System.Threading.Tasks;

namespace Real_ESRGAN_GUI_WPF.Services
{
    // 视图模型只请求交互，不持有 Window、Dispatcher 或文件选择框。
    internal interface IMainWindowService
    {
        string[] PickImages();
        void ShowAbout();
        Task ShowErrorAsync(Exception error);
        Task<bool> ConfirmDiscardAsync(Exception error);
        IBatchPresentation CreateBatchView(CancellationTokenSource cancellation);
    }

    internal interface IBatchPresentation : IBatchView, IDisposable { }
}
