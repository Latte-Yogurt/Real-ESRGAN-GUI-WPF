using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace Real_ESRGAN_GUI_WPF
{
    /// <summary>
    /// 非阻塞提示入口。任意线程都可排队，窗口按入队顺序逐个显示；
    /// 需要等待用户结论时使用返回 Task 的方法。询问无法显示时按取消处理。
    /// </summary>
    public class MessageService
    {
        private static readonly object Gate = new object();
        private static readonly Queue<Request> Pending = new Queue<Request>();
        private static TaskCompletionSource<bool> _idle;

        public static void ShowError(string detail)
        {
            ShowError(detail, null);
        }

        /// <summary>在窗口关闭或无法显示时通知调用方。</summary>
        public static void ShowError(string detail, Action onClosed)
        {
            Enqueue("ErrorTitle", detail, SystemSounds.Hand, onClosed: _ => onClosed?.Invoke());
        }

        public static Task ShowErrorAsync(string detail)
        {
            return Enqueue("ErrorTitle", detail, SystemSounds.Hand);
        }

        public static void ShowWarning(string detail)
        {
            Enqueue("WarningTitle", detail, SystemSounds.Exclamation);
        }

        public static Task ShowWarningAsync(string detail)
        {
            return Enqueue("WarningTitle", detail, SystemSounds.Exclamation);
        }

        public static void ShowInfo(string detail)
        {
            Enqueue("InfoTitle", detail, SystemSounds.Asterisk);
        }

        public static Task ShowInfoAsync(string detail)
        {
            return Enqueue("InfoTitle", detail, SystemSounds.Asterisk);
        }

        /// <summary>仅在用户明确确认时返回 true。</summary>
        public static void AskYesNo(string detail, Action<bool> onResult)
        {
            Enqueue("InfoTitle", detail, SystemSounds.Asterisk, true, onResult);
        }

        public static Task<bool> AskYesNoAsync(string detail)
        {
            return Enqueue("InfoTitle", detail, SystemSounds.Asterisk, true);
        }

        /// <summary>等待已入队、正在显示及关闭回调中追加的提示全部结束。</summary>
        public static Task WaitForIdleAsync()
        {
            lock (Gate) return _idle?.Task ?? Task.CompletedTask;
        }

        private static Task<bool> Enqueue(string titleKey, string detail, SystemSound sound,
            bool question = false, Action<bool> onClosed = null)
        {
            var request = new Request(titleKey, detail, sound, question, onClosed);
            var dispatcher = Application.Current?.Dispatcher;
            if (Unavailable(dispatcher))
            {
                request.Complete(false);
                return request.Result;
            }

            // 在跨线程投递之前登记，避免启动失败后等待空闲时漏掉尚未送达的提示。
            bool start;
            lock (Gate)
            {
                Pending.Enqueue(request);
                start = _idle == null;
                if (start) _idle = NewCompletion();
            }
            if (start) _ = ProcessQueueAsync(dispatcher);
            return request.Result;
        }

        private static bool Unavailable(Dispatcher dispatcher)
        {
            return dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished;
        }

        private static async Task ProcessQueueAsync(Dispatcher dispatcher)
        {
            while (true)
            {
                Request request;
                lock (Gate)
                {
                    if (Pending.Count == 0)
                    {
                        _idle.TrySetResult(true);
                        _idle = null;
                        return;
                    }
                    request = Pending.Dequeue();
                }

                if (Unavailable(dispatcher))
                {
                    request.Complete(false);
                    continue;
                }

                try
                {
                    // 即使在 UI 线程上也异步投递，避免在 Closed 中重入。调度被撤销时，
                    // 由操作任务报告取消；收尾不依赖已经停止的 UI 消息循环。
                    await dispatcher.InvokeAsync(() => Show(dispatcher, request)).Task.ConfigureAwait(false);
                    await request.Result.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    request.Complete(false);
                }
                catch (Exception ex)
                {
                    Trace.TraceError("提示调度失败：{0}", ex.GetType().Name);
                    request.Complete(false);
                }
            }
        }

        private static void Show(Dispatcher dispatcher, Request request)
        {
            if (Unavailable(dispatcher))
            {
                request.Complete(false);
                return;
            }

            MessageWindow window = null;
            void Shutdown(object sender, EventArgs e) => Finish(false);
            void Closed(object sender, EventArgs e) => Finish(!request.Question || window.Confirmed);
            void Finish(bool confirmed)
            {
                dispatcher.ShutdownStarted -= Shutdown;
                if (window != null) window.Closed -= Closed;
                request.Complete(confirmed);
            }

            dispatcher.ShutdownStarted += Shutdown;
            try
            {
                // XAML 已置顶，不设 Owner，主窗口或进度窗隐藏时仍可独立显示。
                window = new MessageWindow();
                if (request.Question) window.ApplyYesNoButtons();
                window.SetTitle(Localization.Get(request.TitleKey));
                window.SetMessage(request.Detail);
                window.Closed += Closed;
                try { request.Sound.Play(); }
                catch (Exception ex) { Trace.TraceWarning("提示音不可用：{0}", ex.GetType().Name); }
                window.Show();
            }
            catch (Exception ex)
            {
                Trace.TraceError("提示窗显示失败：{0}", ex.GetType().Name);
                Finish(false);
                try { window?.Close(); }
                catch (Exception closeError) { Trace.TraceWarning("提示窗清理失败：{0}", closeError.GetType().Name); }
            }
        }

        private static TaskCompletionSource<bool> NewCompletion()
        {
            return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private sealed class Request
        {
            internal readonly string TitleKey;
            internal readonly string Detail;
            internal readonly SystemSound Sound;
            internal readonly bool Question;
            private readonly Action<bool> _onClosed;
            private readonly TaskCompletionSource<bool> _completion = NewCompletion();
            private int _finished;

            internal Request(string titleKey, string detail, SystemSound sound, bool question, Action<bool> onClosed)
            {
                TitleKey = titleKey;
                Detail = detail;
                Sound = sound;
                Question = question;
                _onClosed = onClosed;
            }

            internal Task<bool> Result => _completion.Task;

            internal void Complete(bool confirmed)
            {
                // 关闭、显示异常和调度器退出可能先后到达。回调只执行一次，且必须在
                // 发布完成信号前返回，以便回调中新排入的提示仍属于本轮等待。
                if (Interlocked.Exchange(ref _finished, 1) != 0) return;
                try { _onClosed?.Invoke(confirmed); }
                catch (Exception ex) { Trace.TraceError("提示关闭回调失败：{0}", ex.GetType().Name); }
                finally { _completion.TrySetResult(confirmed); }
            }
        }
    }
}
