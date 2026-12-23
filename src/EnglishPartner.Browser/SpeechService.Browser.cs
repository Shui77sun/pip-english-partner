using System;
using System.Runtime.InteropServices.JavaScript;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Browser;

/// <summary>
/// 浏览器语音：[JSImport] 调 Web Speech API。
/// 朗读（speechSynthesis）通常离线可用；识别（SpeechRecognition）依赖浏览器支持，失败返回 null 回退点词拼句。
/// </summary>
public sealed partial class BrowserSpeechService : ISpeechService
{
    public bool CanSpeak { get; private set; }
    public bool CanListen { get; private set; }

    public BrowserSpeechService()
    {
        try
        {
            CanSpeak = JS_canSpeak();
            CanListen = JS_canListen();
        }
        catch
        {
            CanSpeak = false;
            CanListen = false;
        }
    }

    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;
        try { JS_speak(text); }
        catch { /* 朗读失败静默降级 */ }
        return Task.CompletedTask;
    }

    public async Task<string?> ListenAsync(CancellationToken ct = default)
    {
        if (!CanListen) return null;
        try { return await JS_listen(); }
        catch { return null; }
    }

    [JSImport("globalThis.__epSpeech.speak")]
    internal static partial bool JS_speak(string text);

    [JSImport("globalThis.__epSpeech.canSpeak")]
    internal static partial bool JS_canSpeak();

    [JSImport("globalThis.__epSpeech.canListen")]
    internal static partial bool JS_canListen();

    [JSImport("globalThis.__epSpeech.listen")]
    internal static partial Task<string?> JS_listen();
}
