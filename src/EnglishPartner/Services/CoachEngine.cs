using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using EnglishPartner.Models;

namespace EnglishPartner.Services;

/// <summary>
/// Offline, deterministic coach. It checks key expressions with synonym-aware phrase matching,
/// scores coverage / length / variety, and adds a few targeted grammar reminders.
/// No network or LLM is used.
/// </summary>
public static class CoachEngine
{
    static readonly string[] Empty = [];

    public static TurnFeedback Evaluate(ScenarioTurn turn, string? answer)
    {
        var raw = answer?.Trim() ?? string.Empty;
        var normalized = Normalize(raw);
        var words = Tokenize(normalized);
        int wordCount = words.Count;

        if (raw.Length == 0)
            return Rejected(turn, "还没有输入回答，先试着用英文说一句吧。", wordCount);

        if (words.Count == 0)
        {
            bool hasChinese = raw.Any(c => c >= '\u4e00' && c <= '\u9fff');
            string emptySummary = hasChinese
                ? "请用英文回答，可以借助提示中的关键表达。"
                : "没有识别到英文单词，请用英文说出完整句子。";
            return Rejected(turn, emptySummary, 0);
        }

        if (wordCount < 2)
            return Rejected(turn, $"回答只有 {wordCount} 个英文单词，试着说一个更完整的句子。", wordCount);

        var matched = new List<string>();
        var missed = new List<string>();
        int totalGroups = turn.KeywordGroups.Count;
        string padded = " " + normalized + " ";

        foreach (var group in turn.KeywordGroups)
        {
            bool hit = false;
            foreach (var variant in group.Variants)
            {
                if (ContainsPhrase(padded, variant))
                {
                    hit = true;
                    break;
                }
            }

            if (hit)
                matched.Add(group.Label);
            else
                missed.Add(group.Label);
        }

        double coverage = totalGroups == 0 ? 1 : matched.Count / (double)totalGroups;
        int targetWords = Math.Max(1, turn.TargetWords);
        double lengthRatio = Math.Clamp(wordCount / (double)targetWords, 0, 1);
        int distinctWords = new HashSet<string>(words, StringComparer.Ordinal).Count;
        double variety = Math.Clamp(distinctWords / (double)wordCount / 0.65, 0, 1);

        int score = (int)Math.Round(
            Math.Clamp(coverage * 55 + lengthRatio * 25 + variety * 20, 0, 100),
            MidpointRounding.AwayFromZero);
        score = Math.Clamp(score, 0, 100);
        string rating = RatingFor(score);
        string summary = totalGroups == 0
            ? $"共 {wordCount} 个英文单词"
            : $"命中关键表达 {matched.Count}/{totalGroups} · 共 {wordCount} 个英文单词";

        var grammarTips = GrammarCoach.Check(raw);
        var improvements = BuildImprovements(turn, score, wordCount, missed, grammarTips, normalized);
        string? modelAnswer = score < 85 && turn.SampleAnswers.Count > 0 ? turn.SampleAnswers[0] : null;

        return new TurnFeedback(
            true,
            score,
            rating,
            summary,
            matched,
            missed,
            improvements,
            wordCount,
            modelAnswer);
    }

    public static SessionSummary Summarize(Scenario scenario, IReadOnlyList<TurnFeedback> feedbacks)
    {
        var accepted = new List<TurnFeedback>();
        foreach (var feedback in feedbacks)
        {
            if (feedback.Accepted)
                accepted.Add(feedback);
        }

        int roundCount = accepted.Count;
        int averageScore = 0;
        int totalWords = 0;
        if (roundCount > 0)
        {
            int scoreSum = 0;
            foreach (var feedback in accepted)
            {
                scoreSum += feedback.Score;
                totalWords += feedback.WordCount;
            }

            averageScore = (int)Math.Round(scoreSum / (double)roundCount, MidpointRounding.AwayFromZero);
        }

        string rating = roundCount > 0 ? RatingFor(averageScore) : "继续练习";

        var keyPhrases = new List<string>();
        var seenPhrases = new HashSet<string>(StringComparer.Ordinal);
        foreach (var turn in scenario.Turns)
        {
            foreach (var group in turn.KeywordGroups)
            {
                if (seenPhrases.Add(group.Display))
                    keyPhrases.Add(group.Display);
            }
        }

        var focusPoints = new List<string>();
        foreach (var feedback in accepted)
        {
            foreach (var label in feedback.MissedLabels)
            {
                if (focusPoints.Count >= 4)
                    break;
                if (!focusPoints.Contains(label))
                    focusPoints.Add(label);
            }
        }

        string comment;
        if (roundCount == 0)
            comment = "完成一轮完整回答后，这里会生成你的练习总结。";
        else if (averageScore >= 85)
            comment = "整段对话完成得很出色，关键表达覆盖完整，可以尝试挑战更长的回答。";
        else if (averageScore >= 70)
            comment = "完整完成了整段对话，表达清楚；可以继续打磨词数和句型多样性。";
        else if (averageScore >= 50)
            comment = "能坚持完成整段对话，建议重点复习未命中的关键表达，再练一遍巩固。";
        else
            comment = "已经迈出开口第一步！先熟悉关键表达和提示句型，再重新挑战这个场景。";

        return new SessionSummary(
            scenario.Id,
            scenario.Title,
            roundCount,
            averageScore,
            rating,
            totalWords,
            keyPhrases,
            focusPoints,
            comment);
    }

    /// <summary>Lowercases, unifies apostrophes and turns punctuation into single spaces.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var builder = new StringBuilder(text.Length);
        bool pendingSpace = false;
        foreach (char original in text)
        {
            char c = char.ToLowerInvariant(original);
            if (c is '\u2019' or '\u2018' or '\u02BC' or '`' or '\u00B4')
                c = '\'';

            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '\'')
            {
                if (pendingSpace && builder.Length > 0)
                    builder.Append(' ');
                pendingSpace = false;
                builder.Append(c);
            }
            else
            {
                pendingSpace = true;
            }
        }

        return builder.ToString();
    }

    static IReadOnlyList<string> Tokenize(string normalizedText)
    {
        var words = new List<string>();
        if (normalizedText.Length == 0)
            return words;

        foreach (Match match in WordRegex.Matches(normalizedText))
        {
            string word = match.Value.Trim('\'');
            if (word.Length > 0)
                words.Add(word);
        }

        return words;
    }

    static readonly Regex WordRegex = new(@"[a-z0-9]+(?:'[a-z0-9]+)*", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static bool ContainsPhrase(string paddedText, string variant)
    {
        string normalizedVariant = Normalize(variant);
        if (normalizedVariant.Length == 0)
            return false;

        return paddedText.Contains(" " + normalizedVariant + " ", StringComparison.Ordinal);
    }

    static TurnFeedback Rejected(ScenarioTurn turn, string summary, int wordCount)
    {
        var missed = new List<string>();
        foreach (var group in turn.KeywordGroups)
            missed.Add(group.Label);

        return new TurnFeedback(
            false,
            0,
            "再试一次",
            summary,
            Empty,
            missed,
            new[]
            {
                "先套用「主语 + 动词 + 补充信息」说一个完整英文句子",
                "可以点开「给我提示」查看关键表达和参考句型",
            },
            wordCount);
    }

    static IReadOnlyList<string> BuildImprovements(
        ScenarioTurn turn,
        int score,
        int wordCount,
        IReadOnlyList<string> missed,
        IReadOnlyList<string> grammarTips,
        string normalizedAnswer)
    {
        var tips = new List<string>();

        if (missed.Count > 0)
            tips.Add("补上还没用到的关键表达：" + string.Join("、", missed));

        if (wordCount < turn.TargetWords)
            tips.Add($"回答有 {wordCount} 个词，试着扩展到 {turn.TargetWords} 个词左右，补充原因或细节");

        int grammarAdded = 0;
        foreach (var tip in grammarTips)
        {
            if (grammarAdded >= 2)
                break;
            if (!tips.Contains(tip))
            {
                tips.Add(tip);
                grammarAdded++;
            }
        }

        bool polite = PolitenessRegex.IsMatch(normalizedAnswer);
        if (score < 85 && !polite && tips.Count < 3)
            tips.Add("加入 please / could / thank you 等礼貌表达，会让语气更自然");

        if (score >= 85 && tips.Count == 0)
            tips.Add("表达完整自然，继续保持！");
        else if (score < 85 && tips.Count == 0)
            tips.Add("可以试着在结尾加一个反问，让对话继续下去");

        var distinct = new List<string>();
        foreach (var tip in tips)
        {
            if (distinct.Count >= 4)
                break;
            if (!distinct.Contains(tip))
                distinct.Add(tip);
        }

        if (distinct.Count == 0)
            distinct.Add("再多练几次，尝试说得更流畅自然。");

        return distinct;
    }

    static readonly Regex PolitenessRegex = new(
        @"\b(please|could|would|may|thanks|thank you)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string RatingFor(int score) => score switch
    {
        >= 85 => "出色",
        >= 70 => "不错",
        >= 50 => "继续加油",
        _ => "需要练习",
    };
}

/// <summary>Lightweight regex checks for common learner errors. Used only for tips, never to reject an answer.</summary>
internal static class GrammarCoach
{
    static readonly (Regex Pattern, string Tip)[] Rules =
    [
        (R(@"\bi\s+am\s+agree\b"), "表达同意直接说 I agree，不需要加 am。"),
        (R(@"\b(he|she|it)\s+don't\b"), "he / she / it 后面用 doesn't，不用 don't。"),
        (R(@"\b(he|she|it)\s+(go|like|want|need|have|do|live|work|study|take|make|come|watch|play|eat)\b"),
            "主语是 he / she / it 时，动词要用第三人称单数（如 goes / likes / doesn't）。"),
        (R(@"\bi\s+have\s+\d+\s+years?\s+old\b"), "表达年龄用 I am ... years old，不用 have。"),
        (R(@"\bhow\s+much\s+cost\b|\bhow\s+much\s+is\s+cost\b"), "问价格说 How much does it cost? 或 How much is it?"),
        (R(@"\byesterday\s+i\s+(go|eat|see|meet|buy|am|is|do|have|take)\b"),
            "说昨天发生的事，动词要用过去式（went / ate / saw 等）。"),
        (R(@"\bi\s+very\s+(like|want|need|miss|enjoy)\b"),
            "very 不直接修饰动词，可以说 I really like... 或 I like ... very much。"),
        (R(@"\bthere\s+(have|has)\b"), "表示「有」用 there is / there are，不用 there have。"),
        (R(@"\bdiscuss(?:es|ed|ing)?\s+about\b"), "discuss 后面直接接宾语，不用 about。"),
        (R(@"\b(i\s+am|i'm)\s+interesting\s+in\b"), "描述人感兴趣用 interested in，interesting 用来形容事物本身有趣。"),
        (R(@"\b(can\s+you\s+tell\s+me|could\s+you\s+tell\s+me)\s+where\s+is\b"),
            "间接问句用陈述语序，如 Could you tell me where the station is?"),
        (R(@"\bwant\s+know\b"), "want 后面接 to：I want to know..."),
        (R(@"\bmy\s+name\s+is\s+call\b"), "介绍名字说 My name is... 或 I'm called...。"),
    ];

    public static IReadOnlyList<string> Check(string answer)
    {
        var tips = new List<string>();
        foreach (var (pattern, tip) in Rules)
        {
            if (pattern.IsMatch(answer) && !tips.Contains(tip))
                tips.Add(tip);
        }

        return tips;
    }

    static Regex R(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
}
