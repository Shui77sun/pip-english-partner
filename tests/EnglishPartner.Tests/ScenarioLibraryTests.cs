using System.Collections.Generic;
using System.Linq;
using EnglishPartner.Data;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class ScenarioLibraryTests
{
    [Fact]
    public void Library_contains_six_complete_unique_scenarios()
    {
        var scenarios = ScenarioLibrary.All;
        Assert.Equal(6, scenarios.Count);
        Assert.Equal(scenarios.Count, scenarios.Select(s => s.Id).Distinct().Count());

        var allowedLevels = new HashSet<string> { "A1", "A2", "B1", "B2", "C1" };
        var allowedCategories = new HashSet<string> { "日常", "生活", "出行", "旅行", "学习", "职场" };

        foreach (var scenario in scenarios)
        {
            Assert.False(string.IsNullOrWhiteSpace(scenario.Id));
            Assert.False(string.IsNullOrWhiteSpace(scenario.Title));
            Assert.False(string.IsNullOrWhiteSpace(scenario.Subtitle));
            Assert.False(string.IsNullOrWhiteSpace(scenario.Goal));
            Assert.False(string.IsNullOrWhiteSpace(scenario.Context));
            Assert.Contains(scenario.Level, allowedLevels);
            Assert.Contains(scenario.Category, allowedCategories);
            Assert.Equal(3, scenario.Turns.Count);

            foreach (var turn in scenario.Turns)
            {
                Assert.False(string.IsNullOrWhiteSpace(turn.PartnerLine));
                Assert.False(string.IsNullOrWhiteSpace(turn.PartnerZh));
                Assert.NotEmpty(turn.KeywordGroups);
                Assert.NotEmpty(turn.SampleAnswers);
                Assert.False(string.IsNullOrWhiteSpace(turn.Tip));
                Assert.True(turn.TargetWords >= 6);

                foreach (var group in turn.KeywordGroups)
                {
                    Assert.False(string.IsNullOrWhiteSpace(group.Label));
                    Assert.False(string.IsNullOrWhiteSpace(group.Display));
                    Assert.NotEmpty(group.Variants);
                    Assert.All(group.Variants, v => Assert.False(string.IsNullOrWhiteSpace(v)));
                }
            }
        }
    }

    [Fact]
    public void Default_scenario_is_greetings_and_unknown_id_falls_back_to_first()
    {
        Assert.Equal("greetings", ScenarioLibrary.DefaultScenarioId);
        Assert.Equal("greetings", ScenarioLibrary.Default.Id);
        Assert.Equal("日常寒暄", ScenarioLibrary.Default.Title);
        Assert.Same(ScenarioLibrary.All[0], ScenarioLibrary.GetById("does-not-exist"));
        Assert.Equal("日常寒暄", ScenarioLibrary.GetById("does-not-exist").Title);
        Assert.Same(ScenarioLibrary.Default, ScenarioLibrary.GetById("greetings"));
    }
}
