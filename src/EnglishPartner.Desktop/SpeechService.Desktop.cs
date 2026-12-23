using System;
using System.Linq;
using System.Speech.Synthesis;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Desktop;

#pragma warning disable CA1416 // System.Speech 仅在 Windows 可用；本项目桌面头以 Windows 为目标，其他平台在构造时静默降级

/// <summary>
/// 桌面端语音：System.Speech（Windows SAPI 托管封装，完全离线）朗读 Pip 台词、
/// 词块单词与整句；自动选择英文语音，无英文语音时退回默认语音或禁用。
/// 识别不启用（点词拼句已无需麦克风）。
/// </summary>
public sealed class DesktopSpeechService : ISpeechService
{
    public bool CanSpeak { get; }
    public bool CanListen => false;

    readonly SpeechSynthesizer? _synth;
    readonly object _speakLock = new();

    public DesktopSpeechService()
    {
        try
        {
            _synth = new SpeechSynthesizer();
            var english = _synth.GetInstalledVoices()
                .FirstOrDefault(v => v.Enabled &&
                                     v.VoiceInfo.Culture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase));
            if (english is not null)
                _synth.SelectVoice(english.VoiceInfo.Name);
            else if (_synth.GetInstalledVoices().Count == 0)
            {
                _synth.Dispose();
                _synth = null;
            }

            // 语速放慢一点，适合小朋友听清
            _synth?.Rate = -1;

            CanSpeak = _synth is not null;
        }
        catch
        {
            _synth?.Dispose();
            _synth = null;
            CanSpeak = false;
        }
    }

    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || _synth is null || string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        // Speak 是同步阻塞调用；用后台线程串行播放，避免打断 UI
        return Task.Run(() =>
        {
            try
            {
                lock (_speakLock)
                {
                    ct.ThrowIfCancellationRequested();
                    _synth.Speak(text);
                }
            }
            catch (OperationCanceledException) { }
            catch
            {
                // 朗读失败静默降级为文字显示，不吓到孩子
            }
        }, ct);
    }

    public Task<string?> ListenAsync(CancellationToken ct = default) =>
        Task.FromResult<string?>(null);
}
