using System.Collections.Generic;

namespace EnglishPartner.Models;

/// <summary>One expected meaning in a turn, expressed by any of the synonyms.</summary>
public sealed record KeywordGroup(string Label, string Display, IReadOnlyList<string> Variants);

/// <summary>One conversational turn: what the partner says and what a good answer contains.</summary>
public sealed record ScenarioTurn(
    string PartnerLine,
    string PartnerZh,
    IReadOnlyList<KeywordGroup> KeywordGroups,
    IReadOnlyList<string> SampleAnswers,
    string Tip,
    int TargetWords = 8);

/// <summary>A self-contained practice situation made of several partner turns.</summary>
public sealed record Scenario(
    string Id,
    string Title,
    string Subtitle,
    string Icon,
    string Level,
    string Category,
    string Goal,
    string Context,
    IReadOnlyList<ScenarioTurn> Turns);
