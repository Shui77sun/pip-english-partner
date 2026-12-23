using System;
using System.Collections.Generic;
using AwAUI.UI;
using EnglishPartner.Pages;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class MainPageTests
{
    [Fact]
    public void MainPage_mounts_and_shows_kids_content()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { PlatformLabel = "HeadlessCI", Speech = NullSpeechService.Instance });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("🦉", text);
        Assert.Contains("小英语伙伴", text);
        Assert.Contains("学校的一天", text);
        Assert.Contains("我的小狗", text);
        Assert.Contains("生日聚会", text);
    }

    [Fact]
    public void No_keyboard_input_is_rendered()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        Assert.False(Any(root.RootElement, e => e.Tag == "input"));
    }

    [Fact]
    public void Tapping_tiles_builds_sentence_and_earns_stars()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        SubmitWords(root, "hi pip my name is lin");
        string text = root.RootElement.TextContent;
        Assert.Contains("太棒啦！", text);
        Assert.Contains("第 2 / 3 轮", text);
    }

    [Fact]
    public void Reset_button_clears_selected_tiles()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        var tile = FindTile(root, "my");
        Assert.NotNull(tile);
        root.Input.DispatchClick(tile);
        root.RunFrame();
        root.Input.DispatchClick(FindButton(root, "↩ 重来"));
        root.RunFrame();
        Assert.DoesNotContain("你说的：", root.RootElement.TextContent);
    }

    [Fact]
    public void Three_rounds_with_tiles_finish_with_badge()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        SubmitWords(root, "hi pip my name is lin");
        SubmitWords(root, "my teacher is miss wang");
        SubmitWords(root, "i like art and music");
        string text = root.RootElement.TextContent;
        Assert.Contains("上学小达人", text);
        Assert.Contains("再玩一次", text);
    }

    [Fact]
    public void Back_to_home_returns_to_scenario_picker()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        Assert.Contains("点一点，拼出你的回答：", root.RootElement.TextContent);

        root.Input.DispatchClick(FindButton(root, "🏠 场景"));
        root.RunFrame();

        string text = root.RootElement.TextContent;
        Assert.Contains("今天想和 Pip 玩什么？", text);
        Assert.DoesNotContain("点一点，拼出你的回答：", text);
    }

    [Fact]
    public void Voice_button_hidden_when_speech_unavailable()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = NullSpeechService.Instance });
        root.RunFrame();
        ClickScenarioCard(root, "学校的一天");
        Assert.DoesNotContain("说出来", root.RootElement.TextContent);
    }

    static UIRoot Mount()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = NullSpeechService.Instance });
        root.RunFrame();
        return root;
    }

    static void ClickScenarioCard(UIRoot root, string title)
    {
        var button = Find(root, e => e.Tag == "button" && e.TextContent.Contains(title));
        Assert.NotNull(button);
        root.Input.DispatchClick(button);
        root.RunFrame();
    }

    static Element FindTile(UIRoot root, string word) =>
        Find(root, e => e.Tag == "button" &&
            string.Equals((e.TextContent ?? string.Empty).Trim(), word, StringComparison.OrdinalIgnoreCase));

    static void SubmitWords(UIRoot root, string words)
    {
        foreach (var word in words.Split(' '))
        {
            var tile = FindTile(root, word);
            Assert.NotNull(tile);
            root.Input.DispatchClick(tile);
            root.RunFrame();
        }
        root.Input.DispatchClick(FindButton(root, "发送给 Pip"));
        root.RunFrame();
    }

    private static Element FindButton(UIRoot root, string label) =>
        Find(root, e => e.Tag == "button" && e.TextContent.Contains(label, StringComparison.Ordinal));

    private static bool Any(Element element, Func<Element, bool> predicate)
    {
        if (predicate(element)) return true;
        foreach (var child in element.Children)
            if (Any(child, predicate)) return true;
        return false;
    }

    private static Element Find(UIRoot root, Func<Element, bool> predicate) =>
        Find(root.RootElement, predicate)
        ?? throw new InvalidOperationException($"No matching element in: {string.Join(", ", Tags(root.RootElement))}");

    private static Element? Find(Element element, Func<Element, bool> predicate)
    {
        if (predicate(element)) return element;
        foreach (var child in element.Children)
        {
            Element? found = Find(child, predicate);
            if (found is not null) return found;
        }
        return null;
    }

    private static IEnumerable<string> Tags(Element element)
    {
        yield return $"{element.Tag}:{element.TextContent.Trim()}";
        foreach (var child in element.Children)
        {
            foreach (string tag in Tags(child)) yield return tag;
        }
    }
}
