using System;
using Real_ESRGAN_GUI_WPF.ViewModels;

namespace Real_ESRGAN_GUI_WPF.Tests
{
    internal static partial class Regression
    {
        private static void TestDialogViewModels()
        {
            string language = Parameters.CurrentLanguage;
            try
            {
                Parameters.CurrentLanguage = "en-US";

                string opened = null;
                var about = new AboutViewModel(url => opened = url);
                Check(about.Title == "About Real ESRGAN GUI" && about.ConfirmText == "OK",
                    "about VM text");
                about.GithubCommand.Execute(null);
                Check(opened == "https://github.com/Latte-Yogurt", "about VM URL command");
                bool aboutClosed = false;
                about.CloseRequested += (sender, e) => aboutClosed = true;
                about.ConfirmCommand.Execute(null);
                Check(aboutClosed, "about VM close command");

                var progress = new ProcessViewModel();
                Check(progress.Progress == 0 && progress.IsCancelEnabled && progress.StatusText == "Preparing to process...",
                    "process VM defaults");
                progress.SetProgress(-1);
                Check(progress.Progress == 0, "process VM lower clamp");
                progress.SetProgress(150);
                Check(progress.Progress == 100 && progress.ProgressTitle.EndsWith("100%"), "process VM upper clamp");
                int cancels = 0, minimizes = 0;
                progress.CancelRequested += (sender, e) => cancels++;
                progress.MinimizeRequested += (sender, e) => minimizes++;
                progress.MinimizeCommand.Execute(null);
                progress.CancelCommand.Execute(null);
                progress.CancelCommand.Execute(null);
                Check(minimizes == 1 && cancels == 1 && progress.Cancelled && !progress.IsCancelEnabled,
                    "process VM commands are one-shot");

                var message = new MessageViewModel();
                Check(!message.ShowCancel && message.IsConfirmDefault && message.ConfirmCommand.CanExecute(null),
                    "message VM single button");
                message.ApplyYesNoButtons();
                Check(message.ShowCancel && !message.IsConfirmDefault && message.CancelText == "Cancel",
                    "message VM question buttons");
                message.SetTitle("Question");
                message.SetMessage("Continue?");
                bool requested = false;
                bool? result = null;
                message.CloseRequested += (sender, e) => requested = true;
                message.SetClosedCallback(answer => result = answer);
                message.ConfirmCommand.Execute(null);
                Check(requested && message.Confirmed && !message.CanRespond, "message VM confirm request");
                message.CompleteCloseAttempt(false);
                Check(!message.Confirmed && message.CanRespond, "message VM veto resets state");
                message.CancelCommand.Execute(null);
                message.NotifyClosed();
                Check(result == false && message.IsClosed && !message.CancelCommand.CanExecute(null),
                    "message VM close callback");
            }
            finally
            {
                Parameters.CurrentLanguage = language;
            }
        }
    }
}
