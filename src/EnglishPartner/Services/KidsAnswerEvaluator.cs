using System.Collections.Generic;
using EnglishPartner.Data;
using EnglishPartner.Models;

namespace EnglishPartner.Services;

/// <summary>词块拼句评分：沿用 CoachEngine 关键词匹配，放宽长度/多样性惩罚。</summary>
public static class KidsAnswerEvaluator
{
    public static TurnFeedback Evaluate(Scenario scenario, int turnIndex, string sentence)
    {
        var turn = scenario.Turns[turnIndex];
        var raw = CoachEngine.Evaluate(turn, sentence);
        if (!raw.Accepted)
        {
            return new TurnFeedback(
                false, 0, "再试一次", "再试一次，点选试试这些词～",
                raw.MatchedLabels, raw.MissedLabels, [], raw.WordCount);
        }

        int hit = raw.MatchedLabels.Count;
        int total = turn.KeywordGroups.Count;
        int stars = total == 0 ? 3 : hit switch
        {
            _ when hit >= total => 3,
            _ when hit >= 1 => hit == 1 ? 2 : 3,
            _ => 0,
        };
        int score = stars == 3 ? 90 : stars == 2 ? 75 : 50;

        return new TurnFeedback(
            stars >= 1, score, StarEngine.Encouragement(stars),
            stars >= 1 ? StarEngine.Encouragement(stars) : "再试一次，点选试试这些词～",
            raw.MatchedLabels, raw.MissedLabels, [], raw.WordCount);
    }
}
