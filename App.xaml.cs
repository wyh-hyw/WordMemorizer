using System.IO;
using System.Threading;
using System.Windows;

namespace WordMemorizer;

/// <summary>应用入口：单实例守卫 + 全局异常兜底（写日志，不弹窗打扰）。</summary>
public partial class App : Application
{
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstance = new Mutex(true, @"Local\单词记忆器_v1", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                File.AppendAllText(LogPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {args.Exception}\r\n");
            }
            catch { /* 日志写失败忽略 */ }
            args.Handled = true;
        };

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.ReleaseMutex();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    internal static string LogPath =>
        Path.Combine(AppContext.BaseDirectory, "error.log");
}
