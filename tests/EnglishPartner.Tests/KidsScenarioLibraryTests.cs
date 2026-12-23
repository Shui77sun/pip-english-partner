using System.Linq;
using EnglishPartner.Data;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsScenarioLibraryTests
{
    [Fact]
    public void Library_has_three_kids_scenarios_with_three_turns_each()
    {
        var scenarios = KidsScenarioLibrary.All;
        Assert.Equal(3, scenarios.Count);
        Assert.Equal(new[] { "school-day", "my-dog", "birthday" }, scenarios.Select(s => s.Id).ToArray());
        Assert.Equal("school-day", KidsScenarioLibrary.DefaultScenarioId);
        Assert.Same(scenarios[0], KidsScenarioLibrary.Default);

        foreach (var s in scenarios)
        {
            Assert.Equal(3, s.Turns.Count);
            Assert.Contains("🌱", s.Level); // 儿童版用 🌱 代替 A1
            Assert.NotEmpty(s.Icon);
            foreach (var t in s.Turns)
            {
                Assert.NotEmpty(t.KeywordGroups);
                Assert.NotEmpty(t.SampleAnswers);
                Assert.False(string.IsNullOrWhiteSpace(t.Tip));
                Assert.InRange(t.TargetWords, 4, 8);
            }
        }
    }

    [Fact]
    public void Unknown_id_falls_back_to_first()
    {
        Assert.Same(KidsScenarioLibrary.All[0], KidsScenarioLibrary.GetById("nope"));
    }
}
