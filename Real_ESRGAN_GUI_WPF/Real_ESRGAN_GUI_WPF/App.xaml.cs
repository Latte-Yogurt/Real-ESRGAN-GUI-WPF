using System;
using System.Windows;

namespace Real_ESRGAN_GUI_WPF
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var main = new MainWindow(e.Args);

                // 主进程退出（含崩溃/被结束）时先强杀仍在运行的引擎，防止孤儿进程
                AppDomain.CurrentDomain.ProcessExit += (s, a) => main.KillEngineIfRunning();
                AppDomain.CurrentDomain.UnhandledException += (s, a) => main.KillEngineIfRunning();

                // 被文件关联或"发送到"唤起时，参数处理完就没必要再显示界面了
                if (main.CloseRequested)
                {
                    Shutdown(main.ExitCode);
                    return;
                }

                MainWindow = main;
                main.Show();
            }
            catch (Exception ex)
            {
                // 启动期异常不能静默吞掉，否则命令行批处理会以退出码 0 假成功
                MessageBox.Show(string.Format(Localization.Get("GenericError"), ex.Message),
                    Localization.Get("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                Environment.Exit(1);
            }
        }
    }
}
