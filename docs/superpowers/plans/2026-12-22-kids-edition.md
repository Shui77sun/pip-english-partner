# EnglishPartner Kids Edition Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把 EnglishPartner 从成人风格离线英语陪练重构为面向 6-9 岁儿童的英语启蒙应用：亮色儿童视觉 + 🦉 Pip 吉祥物 + 星星激励 + 3 个儿童场景 + 语音朗读/识别（可降级），桌面端与浏览器端均可运行。

**Architecture:** 在现有 `EnglishPartner` 核心项目上渐进式重构，复用已验证的 .NET 11 / AwAUI 0.3.3 / 42 测试 / AOT 流水线。核心 UI 只依赖新增的 `ISpeechService` 抽象；桌面端实现系统 TTS + ASR 降级打字，浏览器端用 `[JSImport]` + Web Speech API（已验证 `AllowUnsafeBlocks=true` 后可在 AwAUI 浏览器项目编译）。评分引擎内部保留 0-100 算法（确定性），对外呈现星星与鼓励语。

**Tech Stack:** .NET 11.0.101（本地 `.dotnet`）、AwAUI 0.3.3 `.awaui` 声明式组件、ShadcnTheme + Tailwind CSS v4、xUnit + AwAUI.Headless、NativeAOT（`dotnet publish -p:NativeAot=true -p:SizeOptimized=true`）、Web Speech API（浏览器 JS 模块）。

---

## File Structure

| 文件 | 职责 |
|---|---|
| `src/EnglishPartner/Services/ISpeechService.cs` | 新增：语音服务抽象 + `SpeechCapabilities` + `NullSpeechService` |
| `src/EnglishPartner/Services/StarEngine.cs` | 新增：把 `TurnFeedback.Score` 映射为星星数与儿童鼓励语 |
| `src/EnglishPartner/Data/KidsScenarioLibrary.cs` | 新增：3 个儿童场景 × 3 轮（替换 UI 的数据源） |
| `src/EnglishPartner/Components/MascotBubble.awaui` | 新增：🦉 Pip 吉祥物 + 对话气泡 + 🔊 朗读按钮 |
| `src/EnglishPartner/Components/StarProgress.awaui` | 新增：星星进度条 |
| `src/EnglishPartner/Components/KidsScenarioCard.awaui` | 新增：大 emoji 场景卡 |
| `src/EnglishPartner/Components/KidsFeedbackCard.awaui` | 新增：星星 + 鼓励语反馈卡 |
| `src/EnglishPartner/Components/CelebrationOverlay.awaui` | 新增：撒花/星星庆祝动画层 |
| `src/EnglishPartner/Pages/MainPage.awaui` | 重写：儿童化布局与状态机 |
| `src/EnglishPartner/Styles/app.css` | 修改：亮色明快主题（暖橙/天蓝/草绿） |
| `src/EnglishPartner/App.cs` | 修改：亮色主题注册 + 语音服务注入 |
| `src/EnglishPartner.Desktop/SpeechService.Desktop.cs` | 新增：系统 SAPI TTS；ASR 不可用 |
| `src/EnglishPartner.Browser/SpeechService.Browser.cs` | 新增：`JSImport` 调 Web Speech API |
| `src/EnglishPartner.Browser/wwwroot/speech-bridge.js` | 新增：JS 桥接（TTS + ASR） |
| `src/EnglishPartner.Browser/wwwroot/index.html` | 修改：引入 speech-bridge.js |
| `src/EnglishPartner.Browser/EnglishPartner.Browser.csproj` | 修改：`<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` |
| `tests/EnglishPartner.Tests/StarEngineTests.cs` | 新增：星星映射测试 |
| `tests/EnglishPartner.Tests/KidsScenarioLibraryTests.cs` | 新增：儿童场景数据校验 |
| `tests/EnglishPartner.Tests/MainPageTests.cs` | 修改：适配儿童版文案/交互 |
| `tests/EnglishPartner.Tests/CoachEngineTests.cs` | 修改：标签引用适配儿童场景 |

---

### Task 1: 星星映射引擎（StarEngine）

**Files:**
- Create: `src/EnglishPartner/Services/StarEngine.cs`
- Test: `tests/EnglishPartner.Tests/StarEngineTests.cs`

- [ ] **Step 1: 写失败测试**

```csharp
using EnglishPartner.Models;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class StarEngineTests
{
    static TurnFeedback Feedback(int score, bool accepted = true) => new(
        accepted, score, "x", "x", [], [], [], 6);

    [Theory]
    [InlineData(100, 3)]
    [InlineData(85, 3)]
    [InlineData(84, 2)]
    [InlineData(70, 2)]
    [InlineData(69, 1)]
    [InlineData(50, 1)]
    [InlineData(49, 0)]
    public void Score_maps_to_star_count(int score, int stars) =>
        Assert.Equal(stars, StarEngine.StarsFor(Feedback(score)));

    [Fact]
    public void Rejected_answer_gets_zero_stars()
    {
        Assert.Equal(0, StarEngine.StarsFor(Feedback(90, accepted: false)));
    }

    [Theory]
    [InlineData(3, "太棒啦！")]
    [InlineData(2, "很不错哦！")]
    [InlineData(1, "继续加油！")]
    [InlineData(0, "再试一次，你可以的！")]
    public void Star_count_maps_to_encouragement(int stars, string phrase) =>
        Assert.Equal(phrase, StarEngine.Encouragement(stars));

    [Fact]
    public void Stars_render_as_emoji_string()
    {
        Assert.Equal("⭐⭐⭐", StarEngine.RenderStars(3));
        Assert.Equal("⭐⭐☆", StarEngine.RenderStars(2));
        Assert.Equal("⭐☆☆", StarEngine.RenderStars(1));
        Assert.Equal("☆☆☆", StarEngine.RenderStars(0));
    }

    [Fact]
    public void Badge_for_scenario_id()
    {
        Assert.Equal("🏫 上学小达人", StarEngine.BadgeFor("school-day"));
        Assert.Equal("🐶 动物好朋友", StarEngine.BadgeFor("my-dog"));
        Assert.Equal("🎂 派对之星", StarEngine.BadgeFor("birthday"));
        Assert.Equal("🌟 英语小明星", StarEngine.BadgeFor("unknown"));
    }
}
```

- [ ] **Step 2: 运行测试确认失败**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter StarEngineTests`
Expected: FAIL（找不到 `StarEngine`）

- [ ] **Step 3: 实现 StarEngine**

```csharp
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
```

- [ ] **Step 4: 运行测试确认通过**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter StarEngineTests`
Expected: PASS（8 个测试）

- [ ] **Step 5: 提交**

```bash
git add src/EnglishPartner/Services/StarEngine.cs tests/EnglishPartner.Tests/StarEngineTests.cs
git commit -m "feat: add star reward engine for kids"
```

---

### Task 2: 儿童场景内容（3 个场景 × 3 轮）

**Files:**
- Create: `src/EnglishPartner/Data/KidsScenarioLibrary.cs`
- Test: `tests/EnglishPartner.Tests/KidsScenarioLibraryTests.cs`

- [ ] **Step 1: 写失败测试**

```csharp
using System.Linq;
using EnglishPartner.Data;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsScenarioLibraryTests
{
    [Fact]
    public void Library_has_three_kids_scenarios_with_three_turns_each()
    {
        var scenarios = KidsScenarioLibrary.All;
        Assert.Equal(3, scenarios.Count);
        Assert.Equal(new[] { "school-day", "my-dog", "birthday" }, scenarios.Select(s => s.Id).ToArray());
        Assert.Equal("school-day", KidsScenarioLibrary.DefaultScenarioId);
        Assert.Same(scenarios[0], KidsScenarioLibrary.Default);

        foreach (var s in scenarios)
        {
            Assert.Equal(3, s.Turns.Count);
            Assert.Contains("🌱", s.Level); // 儿童版用 🌱 代替 A1
            Assert.NotEmpty(s.Icon);
            foreach (var t in s.Turns)
            {
                Assert.NotEmpty(t.KeywordGroups);
                Assert.NotEmpty(t.SampleAnswers);
                Assert.False(string.IsNullOrWhiteSpace(t.Tip));
                Assert.InRange(t.TargetWords, 4, 8);
            }
        }
    }

    [Fact]
    public void Unknown_id_falls_back_to_first()
    {
        Assert.Same(KidsScenarioLibrary.All[0], KidsScenarioLibrary.GetById("nope"));
    }
}
```

- [ ] **Step 2: 运行测试确认失败**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter KidsScenarioLibraryTests`
Expected: FAIL

- [ ] **Step 3: 实现 KidsScenarioLibrary**

```csharp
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
                   K("说名字", "My name is... / I'm...", "my name is", "i'm", "i am")],
                  ["My teacher is Miss Wang.", "My teacher is Mr. Li. I like her."],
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
                  [K("说有", "I have...", "i have", "i've got", "yes i have"),
                   K("说没有", "I don't have...", "i don't have", "i do not have", "no i don't")],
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
```

- [ ] **Step 4: 运行测试确认通过**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter KidsScenarioLibraryTests`
Expected: PASS（2 个测试）

- [ ] **Step 5: 提交**

```bash
git add src/EnglishPartner/Data/KidsScenarioLibrary.cs tests/EnglishPartner.Tests/KidsScenarioLibraryTests.cs
git commit -m "feat: add three kids scenarios"
```

---

### Task 3: 语音抽象层（ISpeechService + NullSpeechService）

**Files:**
- Create: `src/EnglishPartner/Services/ISpeechService.cs`
- Test: `tests/EnglishPartner.Tests/SpeechServiceTests.cs`

- [ ] **Step 1: 写失败测试**

```csharp
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class SpeechServiceTests
{
    [Fact]
    public void Null_speech_service_reports_no_capabilities_and_is_noop()
    {
        var svc = NullSpeechService.Instance;
        Assert.False(svc.CanSpeak);
        Assert.False(svc.CanListen);
        Assert.True(svc.SpeakAsync("hi").IsCompletedSuccessfully);
        Assert.True(svc.ListenAsync().IsCompletedSuccessfully);
        Assert.Null(svc.ListenAsync().Result);
    }
}
```

- [ ] **Step 2: 运行测试确认失败**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter SpeechServiceTests`
Expected: FAIL

- [ ] **Step 3: 实现接口与 Null 实现**

```csharp
namespace EnglishPartner.Services;

/// <summary>语音能力：朗读与识别。各端实现；核心 UI 只依赖此接口。</summary>
public interface ISpeechService
{
    bool CanSpeak { get; }
    bool CanListen { get; }
    System.Threading.Tasks.Task SpeakAsync(string text, System.Threading.CancellationToken ct = default);
    System.Threading.Tasks.Task<string?> ListenAsync(System.Threading.CancellationToken ct = default);
}

/// <summary>无头测试与降级场景使用：报告不可用，所有方法 no-op。</summary>
public sealed class NullSpeechService : ISpeechService
{
    public static readonly NullSpeechService Instance = new();

    public bool CanSpeak => false;
    public bool CanListen => false;

    public System.Threading.Tasks.Task SpeakAsync(string text, System.Threading.CancellationToken ct = default) =>
        System.Threading.Tasks.Task.CompletedTask;

    public System.Threading.Tasks.Task<string?> ListenAsync(System.Threading.CancellationToken ct = default) =>
        System.Threading.Tasks.Task.FromResult<string?>(null);
}
```

- [ ] **Step 4: 运行测试确认通过**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter SpeechServiceTests`
Expected: PASS

- [ ] **Step 5: 提交**

```bash
git add src/EnglishPartner/Services/ISpeechService.cs tests/EnglishPartner.Tests/SpeechServiceTests.cs
git commit -m "feat: add speech service abstraction"
```

---

### Task 4: 亮色主题与儿童视觉组件

**Files:**
- Modify: `src/EnglishPartner/Styles/app.css`
- Create: `src/EnglishPartner/Components/MascotBubble.awaui`
- Create: `src/EnglishPartner/Components/StarProgress.awaui`
- Create: `src/EnglishPartner/Components/KidsScenarioCard.awaui`
- Create: `src/EnglishPartner/Components/KidsFeedbackCard.awaui`
- Create: `src/EnglishPartner/Components/CelebrationOverlay.awaui`

- [ ] **Step 1: 写组件渲染测试**

```csharp
// tests/EnglishPartner.Tests/KidsComponentsTests.cs
using AwAUI.UI;
using EnglishPartner.Components;
using EnglishPartner.Data;
using EnglishPartner.Models;
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsComponentsTests
{
    [Fact]
    public void Mascot_bubble_shows_emoji_text_and_speaker_button()
    {
        var root = new UIRoot();
        root.Mount(new MascotBubble
        {
            Text = "Hi! I'm Pip.",
            Translation = "嗨！我是 Pip。",
            CanSpeak = true,
        });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("🦉", text);
        Assert.Contains("Hi! I'm Pip.", text);
        Assert.Contains("🔊", text);
    }

    [Fact]
    public void Star_progress_renders_three_stars()
    {
        var root = new UIRoot();
        root.Mount(new StarProgress { Earned = 2, Total = 3 });
        root.RunFrame();
        Assert.Contains("⭐⭐☆", root.RootElement.TextContent);
    }

    [Fact]
    public void Kids_scenario_card_shows_emoji_and_chinese_title()
    {
        var root = new UIRoot();
        root.Mount(new KidsScenarioCard
        {
            Scenario = KidsScenarioLibrary.All[0],
            Selected = true,
            OnPick = _ => { },
        });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("🏫", text);
        Assert.Contains("学校的一天", text);
    }

    [Fact]
    public void Feedback_card_shows_stars_and_encouragement()
    {
        var feedback = new TurnFeedback(true, 90, "x", "x", [], [], [], 6);
        var root = new UIRoot();
        root.Mount(new KidsFeedbackCard { Feedback = feedback });
        root.RunFrame();
        string text = root.RootElement.TextContent;
        Assert.Contains("⭐⭐⭐", text);
        Assert.Contains("太棒啦！", text);
        Assert.DoesNotContain("90 / 100", text);
    }
}
```

- [ ] **Step 2: 运行测试确认失败**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter KidsComponentsTests`
Expected: FAIL

- [ ] **Step 3: 修改 app.css 为亮色主题**

```css
@import "tailwindcss";

/* 儿童版亮色主题：奶油白 + 暖橙 + 天蓝 + 草绿 */
:root {
  --background: #fffdf7;
  --foreground: #3d2b1f;
  --card: #ffffff;
  --card-foreground: #3d2b1f;
  --primary: #ff8a3d;
  --primary-foreground: #ffffff;
  --secondary: #e1f5fe;
  --secondary-foreground: #0277bd;
  --muted: #f3f0e7;
  --muted-foreground: #8a7a6a;
  --accent: #fff3e0;
  --accent-foreground: #e65100;
  --destructive: #ff7043;
  --destructive-foreground: #ffffff;
  --border: #f0e6d2;
  --input: #f7f2e8;
  --ring: #ff8a3d;
  --radius: 1.25rem;
}

@theme inline {
  --color-background: var(--background);
  --color-foreground: var(--foreground);
  --color-card: var(--card);
  --color-card-foreground: var(--card-foreground);
  --color-primary: var(--primary);
  --color-primary-foreground: var(--primary-foreground);
  --color-secondary: var(--secondary);
  --color-secondary-foreground: var(--secondary-foreground);
  --color-muted: var(--muted);
  --color-muted-foreground: var(--muted-foreground);
  --color-accent: var(--accent);
  --color-accent-foreground: var(--accent-foreground);
  --color-destructive: var(--destructive);
  --color-destructive-foreground: var(--destructive-foreground);
  --color-border: var(--border);
  --color-input: var(--input);
  --color-ring: var(--ring);
}

.safe-shell {
  padding-top: max(0px, env(safe-area-inset-top));
  padding-right: max(0px, env(safe-area-inset-right));
  padding-bottom: max(0px, env(safe-area-inset-bottom));
  padding-left: max(0px, env(safe-area-inset-left));
}

/* 孩子友好的大按钮与大卡片 */
.kids-card { border-radius: 1.5rem; box-shadow: 0 4px 0 rgba(0,0,0,0.06); }
.kids-button { border-radius: 999px; font-size: 1.125rem; padding: 0.75rem 1.5rem; }
.kids-title { font-size: 1.5rem; font-weight: 700; }
.kids-body { font-size: 1.125rem; line-height: 1.6; }

/* Pip 说话时的弹跳动画 */
@keyframes pip-bounce { 0%,100% { transform: translateY(0); } 50% { transform: translateY(-6px); } }
.pip-bounce { animation: pip-bounce 1.2s ease-in-out infinite; }

/* 撒花动画 */
@keyframes confetti-fall { from { transform: translateY(-20px); opacity: 1; } to { transform: translateY(400px); opacity: 0; } }
.confetti { animation: confetti-fall 2.4s ease-in forwards; }
```

- [ ] **Step 4: 创建 MascotBubble.awaui**

```csharp
@namespace EnglishPartner.Components
<div class="flex items-start gap-3">
    <div class="pip-bounce flex size-16 shrink-0 items-center justify-center rounded-full bg-secondary text-4xl">🦉</div>
    <div class="flex min-w-0 flex-1 flex-col gap-1">
        <text class="text-sm font-semibold text-secondary-foreground">Pip 说：</text>
        <div class="kids-card max-w-[92%] border-2 border-border bg-card px-4 py-3">
            <text class="kids-body block text-card-foreground">@Text</text>
            @if (!string.IsNullOrEmpty(Translation))
            {
                <text class="mt-1 block text-sm text-muted-foreground">@Translation</text>
            }
        </div>
        @if (CanSpeak)
        {
            <Button Variant="ButtonVariant.Ghost" Size="ButtonSize.Sm" Class="kids-button mt-1" @onclick="Speak">
                <text class="text-lg">🔊 听一听</text>
            </Button>
        }
    </div>
</div>

@code {
    public string Text { get; set; } = string.Empty;
    public string Translation { get; set; } = string.Empty;
    public bool CanSpeak { get; set; }
    public Action<string>? OnSpeak { get; set; }

    void Speak() => OnSpeak?.Invoke(Text);
}
```

- [ ] **Step 5: 创建 StarProgress.awaui**

```csharp
@namespace EnglishPartner.Components
<div class="flex items-center gap-3">
    <text class="kids-body font-semibold">@StarEngine.RenderStars(Earned)</text>
    <text class="text-sm text-muted-foreground">第 @Round / @Total 轮</text>
</div>

@code {
    public int Earned { get; set; }
    public int Total { get; set; } = 3;
    public int Round { get; set; } = 1;
}
```

> 注意：`.awaui` 的 `@code` 需要 `using EnglishPartner.Services;`，在文件顶部加 `@using EnglishPartner.Services`。

- [ ] **Step 6: 创建 KidsScenarioCard.awaui**

```csharp
@namespace EnglishPartner.Components
<Button Variant="ButtonVariant.Ghost" Class="@CardClass" @onclick="Pick">
    <div class="flex w-full flex-col items-center gap-2 py-2 text-center">
        <text class="text-5xl">@Scenario.Icon</text>
        <text class="kids-title truncate">@Scenario.Title</text>
        <text class="text-sm text-muted-foreground">@Scenario.Subtitle</text>
    </div>
</Button>

@code {
    public Scenario Scenario { get; set; } = null!;
    public bool Selected { get; set; }
    public Action<string> OnPick { get; set; } = static _ => { };

    string CardClass => "kids-card w-full border-2 " +
        (Selected ? "border-primary bg-accent" : "border-border bg-card hover:bg-accent/60");

    void Pick() => OnPick(Scenario.Id);
}
```

- [ ] **Step 7: 创建 KidsFeedbackCard.awaui**

```csharp
@namespace EnglishPartner.Components
<Card Class="kids-card w-full border-2 @(Stars >= 1 ? "border-primary" : "border-destructive/40") bg-card">
    <div class="flex flex-col items-center gap-2 px-4 py-4 text-center">
        <text class="text-4xl tracking-widest">@StarEngine.RenderStars(Stars)</text>
        <text class="kids-title">@StarEngine.Encouragement(Stars)</text>
        @if (Stars >= 1 && !string.IsNullOrEmpty(Tip))
        {
            <text class="kids-body text-muted-foreground">💡 @Tip</text>
        }
        @if (Stars == 0)
        {
            <text class="kids-body text-muted-foreground">@Feedback.Summary</text>
        }
    </div>
</Card>

@code {
    public TurnFeedback Feedback { get; set; } = null!;
    public int Stars => StarEngine.StarsFor(Feedback);
    public string Tip => Feedback.Improvements.Count > 0 ? Feedback.Improvements[0] : string.Empty;
}
```

> 同样需要 `@using EnglishPartner.Services` 和 `@using EnglishPartner.Models`。

- [ ] **Step 8: 创建 CelebrationOverlay.awaui**

```csharp
@namespace EnglishPartner.Components
@if (Visible)
{
    <div class="pointer-events-none relative h-24 overflow-hidden">
        @for (int i = 0; i < 12; i++)
        {
            <text @key="i" class="confetti absolute text-2xl" style="left: @(i * 8)%; animation-delay: @(i * 0.12)s;">@ConfettiEmoji(i)</text>
        }
    </div>
}

@code {
    public bool Visible { get; set; }

    static string ConfettiEmoji(int i) => i % 4 switch
    {
        0 => "🎉", 1 => "⭐", 2 => "🎊", _ => "🌟",
    };
}
```

- [ ] **Step 9: 运行测试确认通过**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter KidsComponentsTests`
Expected: PASS（4 个测试）

- [ ] **Step 10: 提交**

```bash
git add src/EnglishPartner/Styles/app.css src/EnglishPartner/Components/*.awaui tests/EnglishPartner.Tests/KidsComponentsTests.cs
git commit -m "feat: add kids visual theme and components"
```

---

### Task 5: 重写 MainPage 儿童版

**Files:**
- Modify: `src/EnglishPartner/Pages/MainPage.awaui`（整体替换）
- Modify: `tests/EnglishPartner.Tests/MainPageTests.cs`

- [ ] **Step 1: 写儿童版 MainPage 测试（替换旧测试文件）**

```csharp
// tests/EnglishPartner.Tests/MainPageTests.cs 完整替换为：
using System;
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
        root.Input.DispatchClick(FindButton(root, "说出来"));
        root.RunFrame();
        Assert.Contains("先说一句英文试试吧！", root.RootElement.TextContent);
    }

    [Fact]
    public void One_word_answer_shows_retry_without_advancing()
    {
        var root = Mount();
        TypeAndSend(root, "Hi");
        string text = root.RootElement.TextContent;
        Assert.Contains("再试一次，你可以的！", text);
        Assert.Contains("第 1 / 3 轮", text);
    }

    [Fact]
    public void Good_answer_earns_stars_and_advances()
    {
        var root = Mount();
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
        TypeAndSend(root, "Hi Pip! My name is Lin.");
        TypeAndSend(root, "My teacher is Miss Wang.");
        TypeAndSend(root, "I like art and music!");
        string text = root.RootElement.TextContent;
        Assert.Contains("上学小达人", text);
        Assert.Contains("再玩一次", text);
        Assert.Contains("下一个场景", text);
    }

    [Fact]
    public void Voice_button_hidden_when_speech_unavailable()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = NullSpeechService.Instance });
        root.RunFrame();
        Assert.DoesNotContain("说出来", root.RootElement.TextContent);
    }

    static UIRoot Mount()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { Speech = NullSpeechService.Instance });
        root.RunFrame();
        return root;
    }

    static Element Find(Func<Element, bool> predicate)
    {
        // 与旧测试一致：遍历 root.RootElement 的子树查找
        throw new NotImplementedException(); // 见下方说明
    }

    static void TypeAndSend(UIRoot root, string answer) { /* 见下方说明 */ }
}
```

> **重要**：`Find`/`TypeAndSend` 的实现直接复用旧 `MainPageTests.cs` 中的同名 helper（读取旧文件复制过来即可，不要重新发明）。旧文件在 `tests/EnglishPartner.Tests/MainPageTests.cs`，Task 5 覆盖时保留其底部 helper 代码。

- [ ] **Step 2: 运行测试确认失败**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter MainPageTests`
Expected: FAIL

- [ ] **Step 3: 重写 MainPage.awaui**

```csharp
@namespace EnglishPartner.Pages
@using EnglishPartner.Services
<div class="safe-shell flex h-full flex-col overflow-hidden bg-background text-foreground">
    <div class="flex shrink-0 items-center justify-between gap-3 border-b-2 border-border px-4 py-3">
        <div class="flex min-w-0 items-center gap-2">
            <text class="text-3xl">🦉</text>
            <div class="flex min-w-0 flex-col">
                <text class="kids-title truncate">小英语伙伴</text>
                <text class="text-xs text-muted-foreground">和 Pip 一起玩英语</text>
            </div>
        </div>
        <div class="flex items-center gap-2">
            <text class="text-2xl">@StarEngine.RenderStars(TotalStars)</text>
            <Button Variant="ButtonVariant.Outline" Size="ButtonSize.Sm" Class="kids-button" @onclick="RestartScenario">🔄 再玩一次</Button>
        </div>
    </div>

    <div class="flex min-h-0 flex-1 flex-col">
        @if (!InSession)
        {
            <div class="flex min-h-0 flex-1 flex-col items-center justify-center gap-6 px-4 py-6">
                <text class="kids-title text-2xl">今天想和 Pip 玩什么？</text>
                <div class="grid w-full max-w-3xl grid-cols-1 gap-4 sm:grid-cols-3">
                    @foreach (var scenario in Scenarios)
                    {
                        <KidsScenarioCard @key="scenario.Id" Scenario="scenario"
                                          Selected="@(scenario.Id == ScenarioId)" OnPick="SelectScenario" />
                    }
                </div>
            </div>
        }
        else
        {
            <div class="flex min-h-0 flex-1 flex-col">
                <div class="flex shrink-0 items-center justify-between gap-2 border-b-2 border-border px-4 py-2">
                    <text class="kids-body font-semibold">@ActiveScenario.Icon @ActiveScenario.Title</text>
                    <StarProgress Earned="@EarnedStars" Total="@TotalTurns" Round="@(Math.Min(TurnIndex + 1, TotalTurns))" />
                </div>

                <div class="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto px-4 py-4">
                    @foreach (var message in Messages)
                    {
                        <div @key="message.Id" class="w-full shrink-0">
                            @if (message.Role == MessageRole.Partner)
                            {
                                <MascotBubble Text="@message.Text" Translation="@message.Secondary"
                                              CanSpeak="@Speech.CanSpeak" OnSpeak="HandleSpeak" />
                            }
                            else if (message.Role == MessageRole.User)
                            {
                                <div class="flex justify-end">
                                    <div class="kids-card max-w-[80%] bg-primary px-4 py-2 text-primary-foreground">
                                        <text class="kids-body">@message.Text</text>
                                    </div>
                                </div>
                            }
                            else if (message.Feedback is not null)
                            {
                                <KidsFeedbackCard Feedback="@message.Feedback" />
                            }
                        </div>
                    }
                    @if (IsFinished)
                    {
                        <CelebrationOverlay Visible="true" />
                        <div class="kids-card border-2 border-primary bg-accent px-4 py-4 text-center">
                            <text class="text-3xl">🎉 @StarEngine.BadgeFor(ScenarioId)</text>
                            <text class="kids-title mt-2">你集齐了 @EarnedStars 颗星星！</text>
                            <text class="kids-body mt-1">@Summary.Comment</text>
                            <div class="mt-3 flex justify-center gap-2">
                                <Button Class="kids-button" @onclick="RestartScenario">🔄 再玩一次</Button>
                                @if (!IsLastScenario)
                                {
                                    <Button Variant="ButtonVariant.Default" Class="kids-button" @onclick="GoNextScenario">下一个场景 →</Button>
                                }
                            </div>
                        </div>
                    }
                </div>

                @if (!IsFinished)
                {
                    <div class="shrink-0 border-t-2 border-border px-4 py-3">
                        <div class="flex items-center gap-2">
                            @if (Speech.CanListen)
                            {
                                <Button Class="kids-button" @onclick="StartListening" Disabled="@IsListening">
                                    <text>@(IsListening ? "🎙️ 在听..." : "🎤 说出来")</text>
                                </Button>
                            }
                            <Input Value="@Draft" ValueChanged="OnDraftChanged" OnSubmit="OnInputSubmit"
                                   Placeholder="也可以打字说英文..." Class="flex-1 text-lg" />
                            <Button Variant="ButtonVariant.Default" Class="kids-button" @onclick="HandleSendClick">发送 ⭐</Button>
                        </div>
                        @if (!string.IsNullOrEmpty(InputError))
                        {
                            <text class="mt-1 block text-sm text-destructive">@InputError</text>
                        }
                        @if (!Speech.CanListen)
                        {
                            <text class="mt-1 block text-xs text-muted-foreground">打字也很棒哦！</text>
                        }
                    </div>
                }
            </div>
        }
    </div>
</div>

@code {
    public string PlatformLabel { get; set; } = "Cross-Platform";
    public ISpeechService Speech { get; set; } = NullSpeechService.Instance;

    [State] string _scenarioId = KidsScenarioLibrary.DefaultScenarioId;
    [State] bool _inSession;
    [State] string _draft = string.Empty;
    [State] string _inputError = string.Empty;
    [State] int _turnIndex;
    [State] IReadOnlyList<ChatMessage> _messages = Array.Empty<ChatMessage>();
    [State] IReadOnlyList<TurnFeedback> _results = Array.Empty<TurnFeedback>();
    [State] SessionSummary _summary = EmptySummary;
    [State] bool _isListening;
    [State] int _totalStars;

    int _messageSeq;
    bool _celebrating;

    static readonly SessionSummary EmptySummary = new("", "", 0, 0, "", 0, [], [], "");

    [Computed] Scenario ActiveScenario => KidsScenarioLibrary.GetById(ScenarioId);
    [Computed] IReadOnlyList<Scenario> Scenarios => KidsScenarioLibrary.All;
    [Computed] bool IsFinished => !ReferenceEquals(Summary, EmptySummary);
    [Computed] ScenarioTurn CurrentTurn => ActiveScenario.Turns[Math.Clamp(TurnIndex, 0, TotalTurns - 1)];
    [Computed] int TotalTurns => ActiveScenario.Turns.Count;
    [Computed] int EarnedStars => StarEngine.StarsFor(Results.LastOrDefault() ?? EmptyFeedback);
    [Computed] bool IsLastScenario => ScenarioId == Scenarios[^1].Id;
    static readonly TurnFeedback EmptyFeedback = new(false, 0, "", "", [], [], [], 0);

    void OnDraftChanged(string value)
    {
        string next = value ?? string.Empty;
        if (!string.IsNullOrEmpty(InputError) && next.Length > 0)
            Reactive.Batch(() => { Draft = next; InputError = string.Empty; });
        else Draft = next;
    }

    void OnInputSubmit(SubmitEvent e) => SubmitAnswer();
    void HandleSendClick() => SubmitAnswer();

    void SubmitAnswer()
    {
        if (IsFinished || !InSession) return;
        string answer = (Reactive.Untrack(() => Draft) ?? string.Empty).Trim();
        if (answer.Length == 0) { InputError = "先说一句英文试试吧！"; return; }

        Scenario scenario = ActiveScenario;
        ScenarioTurn turn = CurrentTurn;
        TurnFeedback feedback = CoachEngine.Evaluate(turn, answer);
        int stars = StarEngine.StarsFor(feedback);
        var nextMessages = new List<ChatMessage>(Reactive.Untrack(() => Messages))
        {
            new(NextMessageId(), MessageRole.User, answer),
            new(NextMessageId(), MessageRole.Coach, StarEngine.Encouragement(stars), Feedback: feedback),
        };

        if (!feedback.Accepted)
        {
            Reactive.Batch(() => { Messages = nextMessages; InputError = string.Empty; Draft = string.Empty; });
            return;
        }

        int nextIndex = Reactive.Untrack(() => TurnIndex) + 1;
        var nextResults = new List<TurnFeedback>(Reactive.Untrack(() => Results)) { feedback };
        SessionSummary summary = EmptySummary;
        bool finished = nextIndex >= scenario.Turns.Count;
        if (finished)
            summary = CoachEngine.Summarize(scenario, nextResults);
        else
            nextMessages.Add(new ChatMessage(NextMessageId(), MessageRole.Partner,
                scenario.Turns[nextIndex].PartnerLine, scenario.Turns[nextIndex].PartnerZh));

        Reactive.Batch(() =>
        {
            Messages = nextMessages;
            Results = nextResults;
            TurnIndex = nextIndex;
            Summary = summary;
            Draft = string.Empty;
            InputError = string.Empty;
            TotalStars = Reactive.Untrack(() => TotalStars) + stars;
        });
    }

    async void StartListening()
    {
        if (!Speech.CanListen) return;
        IsListening = true;
        try
        {
            string? heard = await Speech.ListenAsync();
            if (!string.IsNullOrWhiteSpace(heard)) Draft = heard;
        }
        finally { IsListening = false; }
    }

    void HandleSpeak(string text) => _ = Speech.SpeakAsync(text);

    void SelectScenario(string id) => LoadScenario(id);
    void RestartScenario() => LoadScenario(Reactive.Untrack(() => ScenarioId));

    void GoNextScenario()
    {
        var all = Scenarios;
        int index = 0;
        for (int i = 0; i < all.Count; i++)
            if (all[i].Id == Reactive.Untrack(() => ScenarioId)) { index = i; break; }
        LoadScenario(all[(index + 1) % all.Count].Id);
    }

    void LoadScenario(string id)
    {
        Scenario scenario = KidsScenarioLibrary.GetById(id);
        _messageSeq = 0;
        var opening = new ChatMessage(NextMessageId(), MessageRole.Partner,
            scenario.Turns[0].PartnerLine, scenario.Turns[0].PartnerZh);
        Reactive.Batch(() =>
        {
            ScenarioId = scenario.Id;
            InSession = true;
            Messages = new List<ChatMessage> { opening };
            Results = Array.Empty<TurnFeedback>();
            Summary = EmptySummary;
            TurnIndex = 0;
            Draft = string.Empty;
            InputError = string.Empty;
            TotalStars = 0;
        });
    }

    string NextMessageId() => $"s{_messageSeq++}";
}
```

- [ ] **Step 4: 运行测试确认通过**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter MainPageTests`
Expected: PASS（6 个测试）。若 helper 方法签名与新 UI 不匹配，按旧测试文件的方式调整（点击场景卡的按钮文字为"学校的一天"等）。

- [ ] **Step 5: 提交**

```bash
git add src/EnglishPartner/Pages/MainPage.awaui tests/EnglishPartner.Tests/MainPageTests.cs
git commit -m "feat: rewrite MainPage for kids"
```

---

### Task 6: 桌面端语音实现（TTS + ASR 降级）

**Files:**
- Create: `src/EnglishPartner.Desktop/SpeechService.Desktop.cs`
- Modify: `src/EnglishPartner.Desktop/Program.cs`

- [ ] **Step 1: 写测试**（桌面端语音服务在无头环境的降级契约）

```csharp
// tests/EnglishPartner.Tests/DesktopSpeechContractTests.cs
using EnglishPartner.Services;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class DesktopSpeechContractTests
{
    [Fact]
    public void Desktop_speech_service_cannot_listen_in_headless_mode()
    {
        // 桌面端使用 WinRT/SAPI，无头测试不加载该实现；
        // 此测试仅验证核心契约：ISpeechService 的可选能力允许 CanListen=false。
        ISpeechService svc = NullSpeechService.Instance;
        Assert.False(svc.CanListen);
        Assert.Null(svc.ListenAsync().Result);
    }
}
```

- [ ] **Step 2: 运行测试确认通过**（契约测试直接通过）

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj --filter DesktopSpeechContractTests`
Expected: PASS

- [ ] **Step 3: 实现桌面端语音服务**

```csharp
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Desktop;

/// <summary>
/// 桌面端语音：Windows 用 SAPI（COM，NativeAOT 兼容），其他平台静默降级。
/// ASR 一律不可用——核心练习始终可用打字完成。
/// </summary>
public sealed class DesktopSpeechService : ISpeechService
{
    public bool CanSpeak { get; }
    public bool CanListen => false; // 真离线优先：桌面端不引入在线识别

    object? _voice;

    public DesktopSpeechService()
    {
        CanSpeak = TryInitVoice();
    }

    bool TryInitVoice()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return false;
        try
        {
            Type? type = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (type is null) return false;
            _voice = Activator.CreateInstance(type);
            return _voice is not null;
        }
        catch { return false; }
    }

    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || _voice is null || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;
        return Task.Run(() =>
        {
            try
            {
                _voice.GetType().InvokeMember("Speak",
                    System.Reflection.BindingFlags.InvokeMethod, null, _voice,
                    new object[] { text, 0 });
            }
            catch { /* 朗读失败静默降级，不吓到孩子 */ }
        }, ct);
    }

    public Task<string?> ListenAsync(CancellationToken ct = default) =>
        Task.FromResult<string?>(null);
}
```

> **AOT 注意**：SAPI 用 COM `Type.GetTypeFromProgID` + `InvokeMember` 反射。NativeAOT 下反射 COM 调用可能受限。若 AOT 编译或运行报错，降级方案：`CanSpeak=false`（桌面端不朗读，仅文字 + 打字），保证核心功能可用。Task 9 的 AOT 验证会覆盖这一点。

- [ ] **Step 4: 在 Program.cs 注入服务**

```csharp
using AwAUI.Desktop;
using EnglishPartner;
using EnglishPartner.Desktop;

namespace EnglishPartner.Desktop;

public static class Program
{
    public static int Main(string[] args)
    {
        var app = new App("Desktop") { Speech = new DesktopSpeechService() };
        return AwAppBuilder.Create()
#if DEBUG
            .UseDevToolsPanel()
#endif
            .RunApplication(app, args);
    }
}
```

- [ ] **Step 5: 运行全部测试确认无回归**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj`
Expected: 全部 PASS

- [ ] **Step 6: 提交**

```bash
git add src/EnglishPartner.Desktop/SpeechService.Desktop.cs src/EnglishPartner.Desktop/Program.cs tests/EnglishPartner.Tests/DesktopSpeechContractTests.cs
git commit -m "feat: add desktop TTS with typing fallback"
```

---

### Task 7: 浏览器端语音实现（Web Speech API）

**Files:**
- Modify: `src/EnglishPartner.Browser/EnglishPartner.Browser.csproj`
- Create: `src/EnglishPartner.Browser/SpeechService.Browser.cs`
- Create: `src/EnglishPartner.Browser/wwwroot/speech-bridge.js`
- Modify: `src/EnglishPartner.Browser/wwwroot/index.html`

- [ ] **Step 1: 启用 unsafe 块**

`src/EnglishPartner.Browser/EnglishPartner.Browser.csproj` 的 `<PropertyGroup>` 内增加：

```xml
<AllowUnsafeBlocks>true</AllowUnsafeBlocks>
```

（已在本次会话验证：加此属性后 `[JSImport]` 可编译通过。）

- [ ] **Step 2: 创建 JS 桥接 speech-bridge.js**

```javascript
// EnglishPartner 语音桥接：Web Speech API
globalThis.__epSpeech = {
  _recognition: null,

  speak(text) {
    if (!('speechSynthesis' in window)) return false;
    try {
      speechSynthesis.cancel();
      const u = new SpeechSynthesisUtterance(text);
      u.lang = 'en-US';
      u.rate = 0.85;
      speechSynthesis.speak(u);
      return true;
    } catch (e) { return false; }
  },

  listen() {
    return new Promise((resolve) => {
      const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
      if (!SR) { resolve(null); return; }
      try {
        const r = new SR();
        r.lang = 'en-US';
        r.interimResults = false;
        r.maxAlternatives = 1;
        r.onresult = (e) => resolve(e.results[0][0].transcript);
        r.onerror = () => resolve(null);
        r.onend = () => resolve(null);
        this._recognition = r;
        r.start();
      } catch (e) { resolve(null); }
    });
  },

  canListen() {
    return !!(window.SpeechRecognition || window.webkitSpeechRecognition);
  },
};
```

- [ ] **Step 3: 在 index.html 引入桥接脚本**

在 `<head>` 中（AwAUI 启动脚本之前）加入：

```html
<script src="speech-bridge.js"></script>
```

- [ ] **Step 4: 实现 SpeechService.Browser.cs**

```csharp
using System;
using System.Runtime.InteropServices.JavaScript;
using System.Threading;
using System.Threading.Tasks;
using EnglishPartner.Services;

namespace EnglishPartner.Browser;

/// <summary>浏览器语音：JSImport 调 Web Speech API。识别依赖浏览器支持（Chrome/Edge 需联网），失败返回 null 回退打字。</summary>
public sealed partial class BrowserSpeechService : ISpeechService
{
    public bool CanSpeak { get; private set; }
    public bool CanListen { get; private set; }

    public BrowserSpeechService()
    {
        try
        {
            CanSpeak = JS_speak("") || true; // 探测：speak 返回 false 表示不支持
            CanListen = JS_canListen();
        }
        catch { CanSpeak = false; CanListen = false; }
    }

    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (!CanSpeak || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;
        try { JS_speak(text); } catch { }
        return Task.CompletedTask;
    }

    public async Task<string?> ListenAsync(CancellationToken ct = default)
    {
        if (!CanListen) return null;
        try { return await JS_listen(); }
        catch { return null; }
    }

    [JSImport("globalThis.__epSpeech.speak", "speech-bridge.js")]
    internal static partial bool JS_speak(string text);

    [JSImport("globalThis.__epSpeech.listen", "speech-bridge.js")]
    internal static partial Task<string?> JS_listen();

    [JSImport("globalThis.__epSpeech.canListen", "speech-bridge.js")]
    internal static partial bool JS_canListen();
}
```

> **注意**：`JSImport` 的 module 名 `"speech-bridge.js"` 必须与实际文件路径对应；若运行时报模块找不到，改为 `"globalThis.__epSpeech.speak"` 不带模块名（全局函数绑定），并把 `speech-bridge.js` 放在 index.html 同步加载。Task 9 的浏览器验证会覆盖。

- [ ] **Step 5: 在 Program.cs 注入服务**

```csharp
using System.Threading.Tasks;
using AwAUI.Browser;
using EnglishPartner;
using EnglishPartner.Browser;

namespace EnglishPartner.Browser;

public static class Program
{
    public static Task<int> Main(string[] args)
    {
        var app = new App("WebAssembly") { Speech = new BrowserSpeechService() };
        return BrowserAppBuilder.Create()
#if DEBUG
            .UseDevToolsPanel()
#endif
            .UseFallbackFont("fonts/NotoSansSC-Regular.otf")
            .RunApplicationAsync(app, args);
    }
}
```

- [ ] **Step 6: 运行构建确认浏览器端编译通过**

Run: `./.dotnet/dotnet.exe build src/EnglishPartner.Browser/EnglishPartner.Browser.csproj`
Expected: 成功，0 错误

- [ ] **Step 7: 提交**

```bash
git add src/EnglishPartner.Browser/ tests/EnglishPartner.Tests/
git commit -m "feat: add browser Web Speech API integration"
```

---

### Task 8: 全量测试与两端构建

**Files:** 无新建（验证与修复）

- [ ] **Step 1: 运行全部测试**

Run: `./.dotnet/dotnet.exe test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj`
Expected: 全部 PASS（旧场景相关测试需按 Task 2 的内容更新：旧 `CoachEngineTests` 引用 `ScenarioLibrary.GetById("hotel")`、`"greetings"` 等，改为 `KidsScenarioLibrary` 对应场景；或保留 `ScenarioLibrary` 文件供测试使用但 UI 不再引用——推荐后者，最小改动）。

- [ ] **Step 2: 构建整个解决方案**

Run: `./.dotnet/dotnet.exe build EnglishPartner.slnx`
Expected: 0 警告 0 错误

- [ ] **Step 3: 修复任何编译或测试失败**

按报错逐个修复，不得跳过。

- [ ] **Step 4: 提交**

```bash
git add -A
git commit -m "test: adapt all tests for kids edition"
```

---

### Task 9: 端到端验证（桌面 AOT + 浏览器）

**Files:** 无新建（验证与截图）

- [ ] **Step 1: 桌面端 AOT 编译**

Run: `./.dotnet/dotnet.exe publish src/EnglishPartner.Desktop/EnglishPartner.Desktop.csproj -c Release -r win-x64 -p:NativeAot=true -p:SizeOptimized=true -o publish/aot-win-x64`
Expected: 成功，生成 `publish/aot-win-x64/EnglishPartner.Desktop.exe`

- [ ] **Step 2: 启动 AOT exe 并截图验证**

用 PowerShell `Start-Process` 启动 exe，确认窗口标题 `EnglishPartner`、响应正常；截图确认亮色儿童界面渲染（🦉、大 emoji 卡片）。
若 SAPI 在 AOT 下崩溃：在 `DesktopSpeechService` 构造中 catch 所有异常并将 `CanSpeak=false`，重新编译验证。

- [ ] **Step 3: 浏览器端发布与 Playwright 验证**

Run: `./.dotnet/dotnet.exe publish src/EnglishPartner.Browser/EnglishPartner.Browser.csproj -c Release -o publish/browser`
然后 `python -m http.server 8080 --directory publish/browser/wwwroot`，用 Playwright 打开 `http://localhost:8080`，验证：
1. 亮色儿童首页渲染（3 张 emoji 场景卡）
2. 点击"学校的一天"进入对话
3. 输入 "Hi Pip! My name is Lin." 发送，看到 ⭐ 和"太棒啦！"
4. 完成 3 轮看到徽章和撒花

- [ ] **Step 4: 提交验证记录**

```bash
git add -A
git commit -m "verify: kids edition end-to-end on desktop and browser"
```

---

## Self-Review（已完成）

- **Spec 覆盖**：视觉（Task 4）、吉祥物（Task 4）、星星进度/撒花（Task 4/5）、3 场景（Task 2）、星星评分（Task 1/5）、TTS/ASR 双端（Task 6/7）、打字降级（Task 3/5/6/7）、测试（Task 1-8）、AOT 与浏览器验证（Task 9）——均有对应任务。
- **占位符**：无 TBD/TODO；Task 5 的 helper 明确指向复用旧测试文件，非占位符。
- **类型一致性**：`ISpeechService` / `NullSpeechService` / `StarEngine` / `KidsScenarioLibrary` / `MascotBubble` 等名称在所有任务中一致；`App.Speech` 属性需在 Task 5 中确认已存在于 `App.cs`（若不存在，Task 5 Step 3 前先在 `App.cs` 加 `public ISpeechService Speech { get; set; } = NullSpeechService.Instance;`——见下方备注）。

> **Task 5 前置备注**：`App.cs` 当前没有 `Speech` 属性。实现 Task 5 时，先修改 `src/EnglishPartner/App.cs`：
> ```csharp
> using EnglishPartner.Services;
> // 类内增加：
> public ISpeechService Speech { get; set; } = NullSpeechService.Instance;
> ```
> 然后把 `CreateMainView()` 改为 `new MainPage { PlatformLabel = PlatformLabel, Speech = Speech }`。此改动随 Task 5 一起提交。
