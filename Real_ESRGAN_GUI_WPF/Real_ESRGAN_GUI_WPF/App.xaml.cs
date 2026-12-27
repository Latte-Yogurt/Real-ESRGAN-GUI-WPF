using System;
using System.Threading.Tasks;
using System.Windows;

namespace Real_ESRGAN_GUI_WPF
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            // 初始化及图标拖放模式中，最后一个提示窗关闭并不代表任务完成。
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var session = await Task.Run(AppSession.Open);
                var main = new MainWindow(e.Args, session);
                MainWindow = main;
                if (main.CloseRequested)
                {
                    await MessageService.WaitForIdleAsync();
                    Shutdown(main.ExitCode);
                    return;
                }

                AppDomain.CurrentDomain.ProcessExit += (s, a) => main.KillEngineIfRunning();
                AppDomain.CurrentDomain.UnhandledException += (s, a) => main.KillEngineIfRunning();
                if (main.HasStartupFiles)
                {
                    await main.RunStartupAsync();
                    Shutdown(main.ExitCode);
                    return;
                }

                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
            }
            catch (Exception ex)
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                await MessageService.ShowErrorAsync(string.Format(Localization.Get("GenericError"), ex.Message));
                Shutdown(1);
            }
        }
    }
}
