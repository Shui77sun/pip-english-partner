using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class SpeechServiceTests
{
    [Fact]
    public void Null_speech_service_reports_no_capabilities_and_is_noop()
    {
        var svc = NullSpeechService.Instance;
        Assert.False(svc.CanSpeak);
        Assert.False(svc.CanListen);
        Assert.True(svc.SpeakAsync("hi").IsCompletedSuccessfully);
        Assert.True(svc.ListenAsync().IsCompletedSuccessfully);
        Assert.Null(svc.ListenAsync().Result);
    }
}
