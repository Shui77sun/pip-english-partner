using AwAUI.UI;
using EnglishPartner.Components;
using EnglishPartner.Data;
using EnglishPartner.Models;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsComponentsTests
{
    [Fact]
    public void Mascot_bubble_shows_emoji_text_and_speaker_button()
    {
        var root = new UIRoot();
        root.Mount(new MascotBubble
        {
            Text = "Hi! I'm Pip.",
            Translation = "嗨！我是 Pip。",
            CanSpeak = true,
        });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("🦉", text);
        Assert.Contains("Hi! I'm Pip.", text);
        Assert.Contains("🔊", text);
    }

    [Fact]
    public void Star_progress_renders_three_stars()
    {
        var root = new UIRoot();
        root.Mount(new StarProgress { Earned = 2, Total = 3 });
        root.RunFrame();
        Assert.Contains("⭐⭐☆", root.RootElement.TextContent);
    }

    [Fact]
    public void Kids_scenario_card_shows_emoji_and_chinese_title()
    {
        var root = new UIRoot();
        root.Mount(new KidsScenarioCard
        {
            Scenario = KidsScenarioLibrary.All[0],
            Selected = true,
            OnPick = _ => { },
        });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("🏫", text);
        Assert.Contains("学校的一天", text);
    }

    [Fact]
    public void Feedback_card_shows_stars_and_encouragement()
    {
        var feedback = new TurnFeedback(true, 90, "x", "x", [], [], [], 6);
        var root = new UIRoot();
        root.Mount(new KidsFeedbackCard { Feedback = feedback });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("⭐⭐⭐", text);
        Assert.Contains("太棒啦！", text);
        Assert.DoesNotContain("90 / 100", text);
    }
}
