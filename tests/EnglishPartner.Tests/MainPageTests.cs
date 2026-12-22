using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using EnglishPartner.Data;
using EnglishPartner.Pages;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class MainPageTests
{
    [Fact]
    public void MainPage_mounts_and_renders_initial_content()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { PlatformLabel = "HeadlessCI" });
        root.RunFrame();

        string text = root.RootElement.TextContent;
        Assert.Contains("HeadlessCI", text);
        Assert.Contains("EnglishPartner", text);
        Assert.Contains("离线英语口语陪练", text);
        Assert.Contains("练习场景", text);
        Assert.Contains("日常寒暄", text);
        Assert.Contains("求职面试", text);

        var input = Find(root, e => e.Tag == "input");
        Assert.Equal(string.Empty, input.GetAttribute("value") ?? string.Empty);
        Assert.Equal("用英文回答陪练伙伴...", input.GetAttribute("placeholder"));
    }

    [Fact]
    public void MainPage_empty_submit_shows_validation_error()
    {
        var root = Mount();
        root.Input.DispatchClick(FindButton(root, "发送"));
        root.RunFrame();

        Assert.Contains("请先输入英文回答。", root.RootElement.TextContent);
    }

    [Fact]
    public void MainPage_rejected_answer_is_feedback_only_and_does_not_advance()
    {
        var root = Mount();
        TypeAndSend(root, "Hello");

        string text = root.RootElement.TextContent;
        Assert.Contains("再试一次", text);
        Assert.Contains("回答只有 1 个英文单词", text);
        Assert.Contains("第 1 / 3 轮", text);
        Assert.DoesNotContain("Hello", Find(root, e => e.Tag == "input").GetAttribute("value") ?? string.Empty);
    }

    [Fact]
    public void MainPage_hint_toggle_shows_and_hides_turn_hint()
    {
        var root = Mount();
        root.Input.DispatchClick(FindButton(root, "给我提示"));
        root.RunFrame();

        string hinted = root.RootElement.TextContent;
        Assert.Contains("收起提示", hinted);
        Assert.Contains("参考句型", hinted);
        Assert.Contains(ScenarioLibrary.Default.Turns[0].SampleAnswers[0], hinted);

        root.Input.DispatchClick(FindButton(root, "收起提示"));
        root.RunFrame();
        Assert.DoesNotContain("参考句型", root.RootElement.TextContent);
    }

    [Fact]
    public void MainPage_complete_scenario_shows_summary_and_next_scenario()
    {
        var root = Mount();
        var scenario = ScenarioLibrary.Default;

        foreach (var turn in scenario.Turns)
        {
            TypeAndSend(root, turn.SampleAnswers[0]);
        }

        string text = root.RootElement.TextContent;
        Assert.Contains("本场景已完成", text);
        Assert.Contains("练习完成", text);
        Assert.Contains("共 3 轮", text);
        Assert.Contains("再练一次", text);
        Assert.Contains("下一个场景", text);
        Assert.DoesNotContain("用英文回答陪练伙伴...", text);

        root.Input.DispatchClick(FindButton(root, "下一个场景"));
        root.RunFrame();

        Assert.Contains("餐厅点餐", root.RootElement.TextContent);
        Assert.Contains("第 1 / 3 轮", root.RootElement.TextContent);
    }

    private static UIRoot Mount()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { PlatformLabel = "HeadlessCI" });
        root.RunFrame();
        return root;
    }

    private static void TypeAndSend(UIRoot root, string answer)
    {
        var input = Find(root, e => e.Tag == "input");
        input.Focus();
        root.RunFrame();
        root.Input.DispatchTextInput(answer);
        root.RunFrame();
        root.Input.DispatchClick(FindButton(root, "发送"));
        root.RunFrame();
    }

    private static Element FindButton(UIRoot root, string label) =>
        Find(root, e => e.Tag == "button" && string.Equals(e.TextContent.Trim(), label, StringComparison.Ordinal));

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
