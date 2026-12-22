using System;
using System.Collections.Generic;
using System.Linq;
using EnglishPartner.Data;
using EnglishPartner.Models;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class CoachEngineTests
{
    static ScenarioTurn GreetingTurn => ScenarioLibrary.Default.Turns[0];

    [Theory]
    [InlineData("", false, "再试一次")]
    [InlineData("   ", false, "再试一次")]
    [InlineData("你好，很高兴认识你", false, "再试一次")]
    [InlineData("Hello", false, "再试一次")]
    public void Empty_chinese_or_single_word_answers_are_rejected(string answer, bool accepted, string rating)
    {
        var feedback = CoachEngine.Evaluate(GreetingTurn, answer);

        Assert.Equal(accepted, feedback.Accepted);
        Assert.Equal(0, feedback.Score);
        Assert.Equal(rating, feedback.Rating);
        Assert.Empty(feedback.MatchedLabels);
        Assert.Equal(GreetingTurn.KeywordGroups.Count, feedback.MissedLabels.Count);
        Assert.Null(feedback.ModelAnswer);
        Assert.NotEmpty(feedback.Improvements);
    }

    [Fact]
    public void Normalize_lowercases_apostrophes_and_punctuation()
    {
        Assert.Equal("i'm lin nice to meet you", CoachEngine.Normalize("I’m Lin, nice to meet you!"));
        Assert.Equal("i'm fine", CoachEngine.Normalize("  I'm   fine...  "));
        Assert.Equal("", CoachEngine.Normalize(null));
    }

    [Fact]
    public void Hyphenated_and_spaced_variants_match_equally()
    {
        var hotel = ScenarioLibrary.GetById("hotel");
        var turn = hotel.Turns[1];

        var hyphen = CoachEngine.Evaluate(turn, "What is the wi-fi password for the fifth floor?");
        var spaced = CoachEngine.Evaluate(turn, "What is the wifi password for the fifth floor?");

        Assert.True(hyphen.Accepted);
        Assert.True(spaced.Accepted);
        Assert.Contains("询问 WiFi", hyphen.MatchedLabels);
        Assert.Contains("询问 WiFi", spaced.MatchedLabels);
        Assert.DoesNotContain("询问 WiFi", hyphen.MissedLabels);
    }

    [Fact]
    public void Matching_supports_contractions_curly_apostrophes_and_synonyms()
    {
        var contraction = CoachEngine.Evaluate(
            GreetingTurn,
            "Hi Alex, it’s nice to meet you. My name’s Lin and I’m from Beijing.");
        Assert.True(contraction.Accepted);
        Assert.Contains("介绍姓名", contraction.MatchedLabels);
        Assert.Contains("回应问候", contraction.MatchedLabels);
        Assert.Empty(contraction.MissedLabels);

        var synonym = CoachEngine.Evaluate(GreetingTurn, "Good to meet you! I am Chen.");
        Assert.Contains("介绍姓名", synonym.MatchedLabels);
        Assert.Contains("回应问候", synonym.MatchedLabels);
    }

    [Fact]
    public void High_score_has_no_model_answer_and_low_score_includes_one()
    {
        var high = CoachEngine.Evaluate(GreetingTurn, GreetingTurn.SampleAnswers[0]);
        Assert.True(high.Accepted);
        Assert.True(high.Score >= 85);
        Assert.Equal("出色", high.Rating);
        Assert.Null(high.ModelAnswer);

        var low = CoachEngine.Evaluate(
            ScenarioLibrary.GetById("interview").Turns[0],
            "My name is Lin.");
        Assert.True(low.Accepted);
        Assert.True(low.Score < 85);
        Assert.Equal("需要练习", low.Rating);
        Assert.NotNull(low.ModelAnswer);
        Assert.NotEmpty(low.MissedLabels);
        Assert.Contains(low.Improvements, tip => tip.Contains("关键表达"));
        Assert.True(low.Improvements.Count <= 4);
    }

    [Fact]
    public void Every_authored_sample_answer_is_accepted_and_hits_all_keyword_groups()
    {
        foreach (var scenario in ScenarioLibrary.All)
        {
            for (int i = 0; i < scenario.Turns.Count; i++)
            {
                var turn = scenario.Turns[i];
                foreach (var sample in turn.SampleAnswers)
                {
                    var feedback = CoachEngine.Evaluate(turn, sample);
                    Assert.True(feedback.Accepted, $"{scenario.Id}[{i}] rejected sample: {sample}");
                    Assert.True(feedback.Score >= 70, $"{scenario.Id}[{i}] low score {feedback.Score}: {sample}");
                    Assert.Empty(feedback.MissedLabels);
                    Assert.Equal(turn.KeywordGroups.Count, feedback.MatchedLabels.Count);
                }
            }
        }
    }

    [Theory]
    [InlineData("I am agree with you.", "I agree")]
    [InlineData("He don't like coffee.", "doesn't")]
    [InlineData("She go to school every day.", "第三人称单数")]
    [InlineData("I have 20 years old.", "I am")]
    [InlineData("How much cost this bag?", "How much does it cost")]
    [InlineData("Yesterday I go to the park.", "过去式")]
    [InlineData("I very like this movie.", "I really like")]
    [InlineData("There have many books on the desk.", "there is / there are")]
    [InlineData("We discussed about the plan.", "不用 about")]
    [InlineData("I'm interesting in music.", "interested in")]
    [InlineData("Can you tell me where is the station?", "陈述语序")]
    [InlineData("I want know your name.", "want to know")]
    [InlineData("My name is call Lin.", "I'm called")]
    public void Common_grammar_mistakes_produce_targeted_tips(string answer, string expectedTipFragment)
    {
        var feedback = CoachEngine.Evaluate(GreetingTurn, answer);

        Assert.True(feedback.Accepted);
        Assert.Contains(feedback.Improvements, tip => tip.Contains(expectedTipFragment, StringComparison.Ordinal));
    }

    [Fact]
    public void Grammar_tips_are_capped_at_two_per_feedback_and_length_tip_uses_target_words()
    {
        var feedback = CoachEngine.Evaluate(
            GreetingTurn,
            "I am agree, he don't know, she go home, yesterday I go out, I very like it, there have books.");

        Assert.True(feedback.Accepted);
        int grammarTips = feedback.Improvements.Count(tip =>
            tip.Contains("I agree", StringComparison.Ordinal) ||
            tip.Contains("doesn't", StringComparison.Ordinal) ||
            tip.Contains("第三人称单数", StringComparison.Ordinal) ||
            tip.Contains("过去式", StringComparison.Ordinal) ||
            tip.Contains("I really like", StringComparison.Ordinal) ||
            tip.Contains("there is / there are", StringComparison.Ordinal));
        Assert.Equal(2, grammarTips);
        Assert.True(feedback.Improvements.Count <= 4);
    }

    [Fact]
    public void Natural_answer_without_politeness_gets_politeness_tip_only_when_low_score()
    {
        var turn = ScenarioLibrary.GetById("ordering").Turns[0];
        var low = CoachEngine.Evaluate(turn, "I am ready to order.");
        Assert.Contains(low.Improvements, tip => tip.Contains("please", StringComparison.Ordinal));

        var polite = CoachEngine.Evaluate(turn, "Yes, I'm ready to order. I'd like to have a burger, please.");
        Assert.DoesNotContain(polite.Improvements, tip => tip.Contains("please / could", StringComparison.Ordinal));
    }

    [Fact]
    public void Summarize_uses_only_accepted_feedback()
    {
        var scenario = ScenarioLibrary.Default;
        var first = CoachEngine.Evaluate(scenario.Turns[0], scenario.Turns[0].SampleAnswers[0]);
        var rejected = CoachEngine.Evaluate(scenario.Turns[1], "");
        var second = CoachEngine.Evaluate(scenario.Turns[1], "I'm okay, thanks.");
        Assert.True(first.Accepted);
        Assert.False(rejected.Accepted);
        Assert.True(second.Accepted);

        var summary = CoachEngine.Summarize(scenario, new[] { first, rejected, second });

        Assert.Equal(scenario.Id, summary.ScenarioId);
        Assert.Equal(scenario.Title, summary.ScenarioTitle);
        Assert.Equal(2, summary.RoundCount);
        Assert.Equal((int)Math.Round((first.Score + second.Score) / 2.0, MidpointRounding.AwayFromZero), summary.AverageScore);
        Assert.Equal(first.WordCount + second.WordCount, summary.TotalWords);
        Assert.Equal(CoachEngine.RatingFor(summary.AverageScore), summary.Rating);
        Assert.NotEmpty(summary.KeyPhrases);
        Assert.Equal(scenario.Turns.SelectMany(t => t.KeywordGroups).Select(g => g.Display).Distinct().Count(), summary.KeyPhrases.Count);
        Assert.True(summary.FocusPoints.Count <= 4);
        Assert.All(summary.FocusPoints, p => Assert.Contains(p, second.MissedLabels));
        Assert.DoesNotContain(rejected.MissedLabels[0], summary.FocusPoints.Where(p => !second.MissedLabels.Contains(p)));
    }

    [Fact]
    public void Summarize_with_no_accepted_feedback_returns_practice_prompt()
    {
        var scenario = ScenarioLibrary.Default;
        var rejected = CoachEngine.Evaluate(scenario.Turns[0], "Hello");

        var summary = CoachEngine.Summarize(scenario, new[] { rejected });

        Assert.Equal(0, summary.RoundCount);
        Assert.Equal(0, summary.AverageScore);
        Assert.Equal(0, summary.TotalWords);
        Assert.Equal("继续练习", summary.Rating);
        Assert.Contains("完成一轮完整回答", summary.Comment);
        Assert.Empty(summary.FocusPoints);
        Assert.NotEmpty(summary.KeyPhrases);
    }

    [Theory]
    [InlineData(100, "出色")]
    [InlineData(85, "出色")]
    [InlineData(84, "不错")]
    [InlineData(70, "不错")]
    [InlineData(69, "继续加油")]
    [InlineData(50, "继续加油")]
    [InlineData(49, "需要练习")]
    [InlineData(0, "需要练习")]
    public void Rating_thresholds_are_stable(int score, string expected)
    {
        Assert.Equal(expected, CoachEngine.RatingFor(score));
    }

    [Fact]
    public void Accepted_score_stays_within_zero_to_hundred_and_matches_summary()
    {
        foreach (var scenario in ScenarioLibrary.All)
        {
            for (int i = 0; i < scenario.Turns.Count; i++)
            {
                var feedback = CoachEngine.Evaluate(scenario.Turns[i], scenario.Turns[i].SampleAnswers[0]);
                Assert.InRange(feedback.Score, 0, 100);
                Assert.Contains($"{feedback.WordCount} 个英文单词", feedback.Summary);
                Assert.Equal(scenario.Turns[i].KeywordGroups.Count, feedback.MatchedLabels.Count + feedback.MissedLabels.Count);
            }
        }
    }
}
