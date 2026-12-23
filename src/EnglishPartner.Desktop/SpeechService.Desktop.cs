using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Desktop;

/// <summary>
/// 桌面端语音：Windows SAPI（COM，完全离线）朗读 Pip 台词、词块单词与整句；
/// 识别不启用（点词拼句已无需麦克风），核心练习始终可靠。
/// </summary>
public sealed class DesktopSpeechService : ISpeechService
{
    public bool CanSpeak { get; }
    public bool CanListen => false;

    object? _voice;

    public DesktopSpeechService()
    {
        CanSpeak = TryInitVoice();
    }

    [UnconditionalSuppressMessage("AOT", "IL2072", Justification = "SAPI is a COM object resolved at runtime; failure degrades silently to text-only.")]
    bool TryInitVoice()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return false;
        try
        {
            Type? type = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (type is null) return false;
            _voice = Activator.CreateInstance(type);
            return _voice is not null;
        }
        catch
        {
            return false;
        }
    }

    [UnconditionalSuppressMessage("AOT", "IL2075", Justification = "SAPI is a COM object resolved at runtime; failure degrades silently to text-only.")]
    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || _voice is null || string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        return Task.Run(() =>
        {
            try
            {
                _voice.GetType().InvokeMember("Speak",
                    System.Reflection.BindingFlags.InvokeMethod, null, _voice,
                    new object[] { text, 0 });
            }
            catch
            {
                // 朗读失败静默降级为文字显示，不吓到孩子
            }
        }, ct);
    }

    public Task<string?> ListenAsync(CancellationToken ct = default) =>
        Task.FromResult<string?>(null);
}
