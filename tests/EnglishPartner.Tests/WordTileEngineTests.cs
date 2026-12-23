using System;
using System.Collections.Generic;
using System.Linq;
using EnglishPartner.Data;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class WordTileEngineTests
{
    [Fact]
    public void Every_turn_has_tiles_containing_all_answer_words_plus_distractors()
    {
        foreach (var scenario in KidsScenarioLibrary.All)
        {
            for (int turnIndex = 0; turnIndex < scenario.Turns.Count; turnIndex++)
            {
                var turn = scenario.Turns[turnIndex];
                var tiles = WordTileEngine.Build(scenario, turnIndex);
                var answerWords = turn.SampleAnswers[0]
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(Clean)
                    .Where(w => w.Length > 0)
                    .ToList();

                foreach (var word in answerWords)
                    Assert.Contains(tiles, t => string.Equals(t.Text, word, StringComparison.OrdinalIgnoreCase));

                Assert.Equal(answerWords.Count + 1, tiles.Count); // 恰好 1 个干扰词
                Assert.Equal(tiles.Count, tiles.Select(t => t.Id).Distinct().Count());
            }
        }
    }

    [Fact]
    public void Tile_order_is_deterministic()
    {
        var a = WordTileEngine.Build(KidsScenarioLibrary.All[0], 0);
        var b = WordTileEngine.Build(KidsScenarioLibrary.All[0], 0);
        Assert.Equal(a.Select(t => t.Text), b.Select(t => t.Text));
    }

    [Fact]
    public void Tile_ids_are_stable_across_builds()
    {
        var a = WordTileEngine.Build(KidsScenarioLibrary.All[1], 2);
        var b = WordTileEngine.Build(KidsScenarioLibrary.All[1], 2);
        Assert.Equal(a.Select(t => t.Id), b.Select(t => t.Id));
    }

    static string Clean(string word) =>
        new(word.Trim().ToLowerInvariant().Where(c => char.IsLetter(c) || c == '\'').ToArray());
}
