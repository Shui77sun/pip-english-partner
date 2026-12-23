namespace EnglishPartner.Services;

/// <summary>语音能力：朗读与识别。各端实现；核心 UI 只依赖此接口。</summary>
public interface ISpeechService
{
    bool CanSpeak { get; }
    bool CanListen { get; }
    System.Threading.Tasks.Task SpeakAsync(string text, System.Threading.CancellationToken ct = default);
    System.Threading.Tasks.Task<string?> ListenAsync(System.Threading.CancellationToken ct = default);
}

/// <summary>无头测试与降级场景使用：报告不可用，所有方法 no-op。</summary>
public sealed class NullSpeechService : ISpeechService
{
    public static readonly NullSpeechService Instance = new();

    public bool CanSpeak => false;
    public bool CanListen => false;

    public System.Threading.Tasks.Task SpeakAsync(string text, System.Threading.CancellationToken ct = default) =>
        System.Threading.Tasks.Task.CompletedTask;

    public System.Threading.Tasks.Task<string?> ListenAsync(System.Threading.CancellationToken ct = default) =>
        System.Threading.Tasks.Task.FromResult<string?>(null);
}
