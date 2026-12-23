using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Desktop;

/// <summary>
/// 桌面端语音：调用 Windows PowerShell + .NET Framework System.Speech（Windows 自带，完全离线，AOT 兼容）。
/// speak.ps1 随应用发布；进程启动失败或系统无语音时静默降级为无声音。
/// </summary>
public sealed class DesktopSpeechService : ISpeechService
{
    public bool CanSpeak { get; }
    public bool CanListen => false;

    readonly string _scriptPath;
    readonly SemaphoreSlim _speakGate = new(1, 1);

    public DesktopSpeechService()
        : this(AppContext.BaseDirectory)
    {
    }

    public DesktopSpeechService(string scriptDirectory)
    {
        _scriptPath = Path.Combine(scriptDirectory, "speak.ps1");
        CanSpeak = File.Exists(_scriptPath);
    }

    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        // 串行播放：上一句读完再读下一句，避免多个 powershell 进程同时发声
        return Task.Run(async () =>
        {
            await _speakGate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{_scriptPath}\" -Text \"{Escape(text)}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                    },
                };
                process.Start();
                await process.WaitForExitAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
            catch
            {
                // 朗读失败静默降级为文字显示，不吓到孩子
            }
            finally
            {
                _speakGate.Release();
            }
        }, ct);
    }

    static string Escape(string text) =>
        text.Replace("\"", "'").Replace("`", "").Replace("$", "");

    public Task<string?> ListenAsync(CancellationToken ct = default) =>
        Task.FromResult<string?>(null);
}
