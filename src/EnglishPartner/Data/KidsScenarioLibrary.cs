using System;
using System.Collections.Generic;
using EnglishPartner.Models;

namespace EnglishPartner.Data;

/// <summary>面向 6-9 岁的离线场景：短句、童趣词汇、🌱 入门级。</summary>
public static class KidsScenarioLibrary
{
    public const string DefaultScenarioId = "school-day";

    public static IReadOnlyList<Scenario> All { get; } = CreateAll();

    public static Scenario Default => GetById(DefaultScenarioId);

    public static Scenario GetById(string id)
    {
        foreach (var scenario in All)
            if (string.Equals(scenario.Id, id, StringComparison.Ordinal)) return scenario;
        return All[0];
    }

    static KeywordGroup K(string label, string display, params string[] variants) =>
        new(label, display, variants);

    static ScenarioTurn T(string line, string zh, KeywordGroup[] groups, string[] samples, string tip, int targetWords) =>
        new(line, zh, groups, samples, tip, targetWords);

    static IReadOnlyList<Scenario> CreateAll() =>
    [
        new Scenario(
            "school-day", "学校的一天", "和朋友打招呼、认识老师", "🏫", "🌱 入门", "学校",
            "能用简单英文和朋友打招呼、介绍老师、说出喜欢的课",
            "今天 Pip 和你一起在学校，我们一起认识新朋友吧！",
            [
                T("Hi! I'm Pip. What's your name?",
                  "嗨！我是 Pip。你叫什么名字？",
                  [K("说名字", "My name is... / I'm...", "my name is", "i'm", "i am", "call me"),
                   K("打招呼", "Hi / Hello", "hi", "hello", "hey")],
                  ["Hi Pip! My name is Lin.", "Hello! I'm Lin."],
                  "先说 Hi，再说 My name is... 或 I'm... 就好啦。", 5),
                T("Nice to meet you! Who is your teacher?",
                  "很高兴认识你！你的老师是谁？",
                  [K("说老师", "My teacher is...", "my teacher is", "teacher is", "it is ms", "it is mr"),
                   K("说老师名字", "Miss / Mr / Ms...", "miss", "mrs", "ms", "mr", "her name is", "his name is", "is my teacher")],
                  ["My teacher is Miss Wang.", "My teacher is Mr. Li. I like him."],
                  "用 My teacher is... 告诉 Pip 老师的名字。", 6),
                T("Cool! What class do you like?",
                  "太棒啦！你喜欢什么课？",
                  [K("表达喜欢", "I like...", "i like", "i love", "my favorite"),
                   K("说课程", "art / music / PE / science", "art", "music", "pe", "science", "english", "math")],
                  ["I like art and music!", "I love PE. It is fun."],
                  "用 I like... 说一门你喜欢的课，再加上 and 说另一门。", 6),
            ]),
        new Scenario(
            "my-dog", "我的小狗", "说说宠物、颜色和它在做什么", "🐶", "🌱 入门", "动物",
            "能用简单英文说有没有宠物、它的颜色和它会做什么",
            "Pip 有一只小狗，今天想认识你的宠物朋友！",
            [
                T("Do you have a pet?",
                  "你有宠物吗？",
                  [K("回答有没有", "I have... / I don't have...", "i have", "i've got", "yes i have", "i don't have", "i do not have", "no i don't")],
                  ["Yes, I have a dog!", "No, I don't have a pet."],
                  "有宠物就说 Yes, I have...，没有就说 No, I don't have...", 5),
                T("Wow! What color is it?",
                  "哇！它是什么颜色？",
                  [K("说颜色", "It is... / black / white / brown", "it is", "it's", "black", "white", "brown", "yellow", "golden"),
                   K("说宠物", "dog / cat / bird / fish", "dog", "cat", "bird", "fish", "rabbit")],
                  ["It is a brown dog.", "It's white and black. It's a cat."],
                  "用 It is... 说颜色，再加上 dog 或 cat。", 6),
                T("Cute! What can it do?",
                  "好可爱！它会做什么？",
                  [K("说会做", "It can...", "it can", "he can", "she can", "can run", "can jump"),
                   K("说动作", "run / jump / swim / play", "run", "jump", "swim", "play", "sing", "dance")],
                  ["It can run and jump!", "He can swim. He can play with me."],
                  "用 It can... 说一个动作，再加 and 说第二个。", 6),
            ]),
        new Scenario(
            "birthday", "生日聚会", "送祝福、说年龄、表达感谢", "🎂", "🌱 入门", "生活",
            "能用简单英文送上生日祝福、说自己几岁、表达感谢",
            "今天是 Pip 的生日！我们来开一个英文生日派对。",
            [
                T("Today is my birthday!",
                  "今天是我的生日！",
                  [K("送祝福", "Happy birthday!", "happy birthday", "happy birthday to you"),
                   K("说开心", "Yay / Hooray / Cool", "yay", "hooray", "cool", "wow")],
                  ["Happy birthday, Pip! Yay!", "Happy birthday! Hooray!"],
                  "说 Happy birthday! 再加上 Yay! 就更开心啦。", 4),
                T("Thank you! How old are you?",
                  "谢谢你！你几岁啦？",
                  [K("说年龄", "I am ... years old", "i am", "i'm", "years old"),
                   K("说数字", "seven / eight / nine", "seven", "eight", "nine", "six", "ten")],
                  ["I am eight years old.", "I'm nine years old!"],
                  "用 I am... years old 告诉 Pip 你的年龄。", 5),
                T("Yay! This cake is for you!",
                  "耶！这个蛋糕送给你！",
                  [K("说感谢", "Thank you / Thanks", "thank you", "thanks", "thank you so much"),
                   K("说喜欢", "I like it / It is yummy", "i like it", "it is yummy", "it's yummy", "so good")],
                  ["Thank you! I like it!", "Thanks, Pip! It is yummy."],
                  "先说 Thank you!，再说 I like it! 就更棒啦。", 5),
            ]),
    ];
}
