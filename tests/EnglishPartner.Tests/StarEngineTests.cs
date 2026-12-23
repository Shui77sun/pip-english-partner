using EnglishPartner.Models;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class StarEngineTests
{
    static TurnFeedback Feedback(int score, bool accepted = true) => new(
        accepted, score, "x", "x", [], [], [], 6);

    [Theory]
    [InlineData(100, 3)]
    [InlineData(85, 3)]
    [InlineData(84, 2)]
    [InlineData(70, 2)]
    [InlineData(69, 1)]
    [InlineData(50, 1)]
    [InlineData(49, 0)]
    public void Score_maps_to_star_count(int score, int stars) =>
        Assert.Equal(stars, StarEngine.StarsFor(Feedback(score)));

    [Fact]
    public void Rejected_answer_gets_zero_stars()
    {
        Assert.Equal(0, StarEngine.StarsFor(Feedback(90, accepted: false)));
    }

    [Theory]
    [InlineData(3, "太棒啦！")]
    [InlineData(2, "很不错哦！")]
    [InlineData(1, "继续加油！")]
    [InlineData(0, "再试一次，你可以的！")]
    public void Star_count_maps_to_encouragement(int stars, string phrase) =>
        Assert.Equal(phrase, StarEngine.Encouragement(stars));

    [Fact]
    public void Stars_render_as_emoji_string()
    {
        Assert.Equal("⭐⭐⭐", StarEngine.RenderStars(3));
        Assert.Equal("⭐⭐☆", StarEngine.RenderStars(2));
        Assert.Equal("⭐☆☆", StarEngine.RenderStars(1));
        Assert.Equal("☆☆☆", StarEngine.RenderStars(0));
    }

    [Fact]
    public void Badge_for_scenario_id()
    {
        Assert.Equal("🏫 上学小达人", StarEngine.BadgeFor("school-day"));
        Assert.Equal("🐶 动物好朋友", StarEngine.BadgeFor("my-dog"));
        Assert.Equal("🎂 派对之星", StarEngine.BadgeFor("birthday"));
        Assert.Equal("🌟 英语小明星", StarEngine.BadgeFor("unknown"));
    }
}
