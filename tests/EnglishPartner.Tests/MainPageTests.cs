using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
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
    public void Empty_submit_shows_gentle_prompt()
    {
        var root = Mount();
        // 先点击场景卡进入会话，再点发送
        ClickScenarioCard(root, "学校的一天");
        root.Input.DispatchClick(FindButton(root, "发送 ⭐"));
        root.RunFrame();
        Assert.Contains("先说一句英文试试吧！", root.RootElement.TextContent);
    }

    [Fact]
    public void One_word_answer_shows_retry_without_advancing()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        TypeAndSend(root, "Hi");
        string text = root.RootElement.TextContent;
        Assert.Contains("再试一次，你可以的！", text);
        Assert.Contains("第 1 / 3 轮", text);
    }

    [Fact]
    public void Good_answer_earns_stars_and_advances()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        TypeAndSend(root, "Hi Pip! My name is Lin.");
        string text = root.RootElement.TextContent;
        Assert.Contains("⭐", text);
        Assert.Contains("太棒啦！", text);
        Assert.Contains("第 2 / 3 轮", text);
    }

    [Fact]
    public void Three_good_answers_finish_with_badge()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        TypeAndSend(root, "Hi Pip! My name is Lin.");
        TypeAndSend(root, "My teacher is Miss Wang.");
        TypeAndSend(root, "I like art and music!");
        string text = root.RootElement.TextContent;
        Assert.Contains("上学小达人", text);
        Assert.Contains("再玩一次", text);
        Assert.Contains("下一个场景", text);
        Assert.Contains("你集齐了 9 颗星星！", text);
    }

    [Fact]
    public void Voice_button_hidden_when_speech_unavailable()
    {
        var root = Mount();
        ClickScenarioCard(root, "学校的一天");
        Assert.DoesNotContain("说出来", root.RootElement.TextContent);
    }

    [Fact]
    public void Voice_listen_failure_shows_gentle_prompt()
    {
        var speech = new ThrowingSpeech();
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = speech });
        root.RunFrame();
        ClickScenarioCard(root, "学校的一天");
        Assert.Contains("说出来", root.RootElement.TextContent);

        root.Input.DispatchClick(FindButton(root, "🎤 说出来"));
        root.RunFrame();
        Assert.Contains("没听清，再试一次吧！", root.RootElement.TextContent);
    }

    [Fact]
    public void Voice_listen_result_fills_draft()
    {
        var speech = new ScriptedSpeech("Hi Pip! My name is Lin.");
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = speech });
        root.RunFrame();
        ClickScenarioCard(root, "学校的一天");

        root.Input.DispatchClick(FindButton(root, "🎤 说出来"));
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.DoesNotContain("没听清", text);
        var input = Find(root, e => e.Tag == "input");
        Assert.Equal("Hi Pip! My name is Lin.", input.GetAttribute("value"));
    }

    [Fact]
    public void Voice_speak_failure_is_swallowed()
    {
        var speech = new ThrowingSpeech();
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = speech });
        root.RunFrame();
        ClickScenarioCard(root, "学校的一天");

        root.Input.DispatchClick(FindButton(root, "🔊 听一听"));
        root.RunFrame();
        Assert.DoesNotContain("没听清", root.RootElement.TextContent);
        Assert.Contains("Hi! I'm Pip. What's your name?", root.RootElement.TextContent);
    }

    sealed class ThrowingSpeech : ISpeechService
    {
        public bool CanSpeak => true;
        public bool CanListen => true;
        public Task SpeakAsync(string text, CancellationToken ct = default) =>
            Task.FromException(new InvalidOperationException("speak failed"));
        public Task<string?> ListenAsync(CancellationToken ct = default) =>
            Task.FromException<string?>(new InvalidOperationException("listen failed"));
    }

    sealed class ScriptedSpeech(string heard) : ISpeechService
    {
        public bool CanSpeak => false;
        public bool CanListen => true;
        public Task SpeakAsync(string text, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string?> ListenAsync(CancellationToken ct = default) => Task.FromResult<string?>(heard);
    }

    private static UIRoot Mount()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = NullSpeechService.Instance });
        root.RunFrame();
        return root;
    }

    private static void ClickScenarioCard(UIRoot root, string title)
    {
        // 复用旧 helper 的查找逻辑：找到包含该标题文本的 Button 元素并 DispatchClick
        var button = Find(root, e => e.Tag == "button" && e.TextContent.Contains(title));
        Assert.NotNull(button);
        root.Input.DispatchClick(button);
        root.RunFrame();
    }

    private static void TypeAndSend(UIRoot root, string answer)
    {
        var input = Find(root, e => e.Tag == "input");
        input.Focus();
        root.RunFrame();
        root.Input.DispatchTextInput(answer);
        root.RunFrame();
        root.Input.DispatchClick(FindButton(root, "发送 ⭐"));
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
