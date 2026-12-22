using System;
using EnglishPartner.Models;

namespace EnglishPartner.Services;

/// <summary>儿童版激励：把内部 0-100 分映射为星星与鼓励语。</summary>
public static class StarEngine
{
    public static int StarsFor(TurnFeedback feedback)
    {
        if (!feedback.Accepted) return 0;
        return feedback.Score switch
        {
            >= 85 => 3,
            >= 70 => 2,
            >= 50 => 1,
            _ => 0,
        };
    }

    public static string Encouragement(int stars) => stars switch
    {
        3 => "太棒啦！",
        2 => "很不错哦！",
        1 => "继续加油！",
        _ => "再试一次，你可以的！",
    };

    public static string RenderStars(int stars)
    {
        int n = Math.Clamp(stars, 0, 3);
        return new string('⭐', n) + new string('☆', 3 - n);
    }

    public static string BadgeFor(string scenarioId) => scenarioId switch
    {
        "school-day" => "🏫 上学小达人",
        "my-dog" => "🐶 动物好朋友",
        "birthday" => "🎂 派对之星",
        _ => "🌟 英语小明星",
    };
}
