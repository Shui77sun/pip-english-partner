using System;
using System.Collections.Generic;
using System.Linq;
using EnglishPartner.Models;

namespace EnglishPartner.Services;

/// <summary>词块模型：孩子点选拼句的一个英文单词。</summary>
public sealed record WordTile(string Id, string Text);

/// <summary>确定性词块生成：正确词 + 1 个同场景干扰词，按固定种子打乱。</summary>
public static class WordTileEngine
{
    public static IReadOnlyList<WordTile> Build(Scenario scenario, int turnIndex)
    {
        var turn = scenario.Turns[turnIndex];
        var answer = turn.SampleAnswers.Count > 0 ? turn.SampleAnswers[0] : string.Empty;
        var correct = Tokenize(answer);
        var distractor = PickDistractor(scenario, turnIndex, correct);

        string key = scenario.Id + ":" + turnIndex;
        var all = new List<string>(correct);
        if (distractor is not null) all.Add(distractor);

        // 确定性打乱：按 (固定种子 hash + 文本 hash) 排序
        var ordered = all
            .Select((text, idx) => (Text: text, Idx: idx, Sort: Hash(key + "|" + text + "|" + idx)))
            .OrderBy(x => x.Sort)
            .ThenBy(x => x.Text, StringComparer.Ordinal)
            .ToList();

        return ordered
            .Select((x, i) => new WordTile($"{key}-t{i}", x.Text))
            .ToList();
    }

    static int Hash(string s)
    {
        unchecked
        {
            int h = unchecked((int)0x811C9DC5); // FNV-1a 32-bit offset basis
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return h;
        }
    }

    static List<string> Tokenize(string answer) =>
        answer.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(Clean)
            .Where(w => w.Length > 0)
            .ToList();

    static string Clean(string word) =>
        new(word.Trim().ToLowerInvariant().Where(c => char.IsLetter(c) || c == '\'').ToArray());

    static string? PickDistractor(Scenario scenario, int turnIndex, IReadOnlyList<string> correct)
    {
        var used = new HashSet<string>(correct, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < scenario.Turns.Count; i++)
        {
            if (i == turnIndex) continue;
            var turn = scenario.Turns[i];
            if (turn.SampleAnswers.Count == 0) continue;
            foreach (var word in Tokenize(turn.SampleAnswers[0]))
            {
                if (word.Length >= 3 && !used.Contains(word))
                    return word;
            }
        }
        return null;
    }
}
