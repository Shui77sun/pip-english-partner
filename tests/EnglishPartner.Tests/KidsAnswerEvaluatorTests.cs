using EnglishPartner.Data;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsAnswerEvaluatorTests
{
    [Fact]
    public void Perfect_tiles_answer_gets_three_stars()
    {
        var fb = KidsAnswerEvaluator.Evaluate(KidsScenarioLibrary.All[0], 0, "Hi Pip! My name is Lin.");
        Assert.True(fb.Accepted);
        Assert.Equal(3, StarEngine.StarsFor(fb));
    }

    [Fact]
    public void Answer_with_only_one_keyword_group_gets_accepted()
    {
        var fb = KidsAnswerEvaluator.Evaluate(KidsScenarioLibrary.All[0], 0, "my name is lin");
        Assert.True(fb.Accepted);
        Assert.True(StarEngine.StarsFor(fb) >= 1);
    }

    [Fact]
    public void Distractor_only_answer_is_rejected_with_gentle_summary()
    {
        var fb = KidsAnswerEvaluator.Evaluate(KidsScenarioLibrary.All[0], 0, "dog");
        Assert.False(fb.Accepted);
        Assert.Contains("再试", fb.Summary);
    }
}
