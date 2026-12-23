using System.Collections.Generic;

namespace EnglishPartner.Models;

public enum MessageRole
{
    Partner,
    User,
    Coach,
}

/// <summary>A message in the practice thread. Coach messages carry per-turn feedback.</summary>
public sealed record ChatMessage(
    string Id,
    MessageRole Role,
    string Text,
    string? Secondary = null,
    TurnFeedback? Feedback = null);

/// <summary>Result of evaluating one learner answer against a scenario turn.</summary>
public sealed record TurnFeedback(
    bool Accepted,
    int Score,
    string Rating,
    string Summary,
    IReadOnlyList<string> MatchedLabels,
    IReadOnlyList<string> MissedLabels,
    IReadOnlyList<string> Improvements,
    int WordCount,
    string? ModelAnswer = null);

/// <summary>Aggregate result shown when all turns of a scenario are completed.</summary>
public sealed record SessionSummary(
    string ScenarioId,
    string ScenarioTitle,
    int RoundCount,
    int AverageScore,
    string Rating,
    int TotalWords,
    IReadOnlyList<string> KeyPhrases,
    IReadOnlyList<string> FocusPoints,
    string Comment);
