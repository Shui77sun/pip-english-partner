# EnglishPartner 儿童版重构设计

**日期**：2026-12-22
**状态**：待用户确认
**目标**：把现有成人风格的离线英语陪练应用，重构为面向 6-9 岁儿童的英语启蒙应用。

## 1. 背景与决策摘要

现有应用（EnglishPartner）是一个基于 AwAUI 0.3.3 + .NET 11 的离线英语口语陪练，采用 Shadcn 深色后台风格、0-100 分考官式反馈、成人场景（求职面试/看医生等）。用户评估后认为该设计对 6-9 岁儿童过于简陋且不合适，决定彻底重构。

已确认的决策：

| 决策项 | 结论 |
|---|---|
| 目标年龄 | 6-9 岁低龄启蒙 |
| 改造范围 | 视觉大改 + TTS 朗读 + ASR 语音输入 + 内容重写 + 游戏化激励 |
| 目标平台 | 桌面端（Windows AOT）与浏览器端（WebAssembly）都要 |
| 语音识别取舍 | 真离线优先，桌面端可降级——打字输入永远是可靠回退，语音是"有则用、无则退"的增强 |
| 吉祥物 | emoji 大脸 + 气泡（🦉 小猫头鹰 Pip） |
| 内容规模 | 先做 3 个儿童场景 × 3 轮，验证风格后再补齐 |
| 激励机制 | 星星 + 鼓励语 + 撒花；不显示 0-100 分；答错温柔重试 |

## 2. 技术约束（探查结论）

1. **AwAUI 无内置 TTS/ASR**：AwAUI 0.3.3 提供 `AwAUI.Media.*`（原生音频播放）与 WebView，但没有语音合成/识别 API。
2. **浏览器端可调用 Web Speech API**：`AwAUI.Browser.dll` 含 `InvokeJS`（71 处）及 `JSImport/JSExport` 支持，可在 C# 中调用 `speechSynthesis`（朗读）与 `SpeechRecognition`（识别）。注意：Chrome/Edge 的 `SpeechRecognition` 依赖在线服务，不满足完全离线。
3. **桌面端 NativeAOT 无现成离线 ASR**：WinRT SpeechRecognizer 与 Whisper 小模型集成复杂，且会显著增加 AOT 体积与构建难度。
4. **现有基础设施可用且已验证**：.NET 11 SDK（本地 `.dotnet`）、42 个无头测试、AOT 编译（单文件 11.77MB）均已在本机跑通。

## 3. 总体架构（方案 A：渐进式重构）

在现有 `EnglishPartner` 核心项目上直接改造，复用构建/测试/AOT 流水线。新增一个语音抽象层，按端提供实现：

```
src/EnglishPartner/                    # 共享核心（UI + 模型 + 数据 + 规则引擎）
├── Services/
│   ├── CoachEngine.cs                 # 保留，评分改为星星制（保留内部分数）
│   ├── ISpeechService.cs              # 新增：语音服务抽象（SpeakAsync / ListenAsync / Capabilities）
│   └── KidsContent.cs                 # 新增（或替换 ScenarioLibrary）：3 个儿童场景 × 3 轮
├── Components/
│   ├── MascotBubble.awaui             # 新增：🦉 Pip 吉祥物 + 对话气泡
│   ├── StarProgress.awaui             # 新增：星星进度条
│   ├── KidsScenarioCard.awaui         # 新增：大 emoji 场景卡
│   ├── KidsFeedbackCard.awaui         # 新增：星星 + 鼓励语反馈卡
│   └── CelebrationOverlay.awaui       # 新增：撒花/星星动画层
├── Pages/MainPage.awaui               # 重做：儿童化布局
├── Styles/app.css                     # 改为亮色明快主题
└── App.cs                             # 注册亮色主题，注入 ISpeechService
src/EnglishPartner.Desktop/            # 桌面端头项目
├── SpeechService.Desktop.cs           # 新增：系统 TTS（SAPI/WinRT）朗读；ASR 不可用→降级打字
src/EnglishPartner.Browser/            # 浏览器端头项目
├── SpeechService.Browser.cs           # 新增：JS 互操作调 Web Speech API
└── wwwroot/index.html                 # 注入 JS 桥接函数
tests/EnglishPartner.Tests/            # 保留 42 个测试并新增：星星制、儿童内容、语音降级逻辑
```

### 3.1 语音抽象层接口

```csharp
public interface ISpeechService
{
    bool CanSpeak { get; }
    bool CanListen { get; }
    Task SpeakAsync(string text, CancellationToken ct = default);
    Task<string?> ListenAsync(CancellationToken ct = default); // null = 不支持或识别失败
}
```

- **核心 UI 只依赖接口**，通过构造注入或 `App.Services` 获取具体实现。
- **无头测试**注入 `NullSpeechService`（CanSpeak/CanListen 均为 false，所有方法 no-op），保证测试确定性。
- **桌面端**：`CanSpeak=true`（系统 SAPI/WinRT TTS），`CanListen=false`（降级提示"用键盘打字也棒棒哒"）。
- **浏览器端**：`CanSpeak=true`（speechSynthesis），`CanListen=true`（SpeechRecognition，需在线；离线时返回 null 并提示打字）。

### 3.2 数据流

1. 启动 → 亮色主题 + 场景选择页（3 张大 emoji 卡片）。
2. 选中场景 → Pip 用气泡说第一句英文（同时点 🔊 可朗读）。
3. 孩子回答：点 🎤（若支持）说话，或直接在输入框打字 → 提交。
4. `CoachEngine.Evaluate` 内部沿用关键词匹配评分，但对外输出改为 1-3 颗星 + 鼓励语；不通过时给温柔提示并允许重试（不扣星、不进入下一轮）。
5. 每轮通过 → 星星入袋 + 撒花动画 → Pip 说下一句。
6. 3 轮完成 → 庆祝页：集齐的星星、鼓励徽章、"再玩一次 / 下一个场景"两个大按钮。

## 4. 视觉设计

### 4.1 主题与排版

- **亮色明快主题**：奶油白背景（`#FFFDF7`）、主色暖橙（`#FF8A3D`）、辅助色天蓝（`#4FC3F7`）与草绿（`#81C784`）。通过 Shadcn 主题注册自定义亮色调色板实现。
- **字号整体放大 1.3-1.5 倍**：正文 18-20px，场景标题 24px，按钮文字 18px；去除所有 `text-[11px]` 成人级小字。
- **圆角与留白**：卡片圆角 ≥ 20px，按钮圆角 999px（胶囊形），间距加大。
- **全屏自适应**：桌面窗口保持 1040×700，浏览器端响应式；隐藏所有 A1/A2/B1 等 CEFR 标签，改为 🌱 入门 / 🌿 进阶。

### 4.2 页面结构

```
┌─────────────────────────────────────────────────┐
│  🦉 EnglishPartner 小英语伙伴      ⭐⭐⭐ 星星总数 │  ← 顶部：大标题 + 星星计数
├─────────────────────────────────────────────────┤
│                                                 │
│   选场景：                                      │
│   ┌──────────┐ ┌──────────┐ ┌──────────┐       │
│   │   🏫     │ │   🐶     │ │   🎂     │       │  ← 3 张大 emoji 场景卡
│   │ 学校的一天│ │ 我的小狗 │ │ 生日聚会 │       │
│   └──────────┘ └──────────┘ └──────────┘       │
│                                                 │
│   练习中：                                      │
│        🦉  Pip 说：                             │
│   ┌───────────────────────────────────────┐     │
│   │  Hi! I'm Pip. What's your name?   🔊  │     │  ← 吉祥物气泡 + 朗读按钮
│   └───────────────────────────────────────┘     │
│                                                 │
│   ⭐⭐☆  第 1 轮 / 共 3 轮                      │  ← 星星进度
│                                                 │
│   [  🎤 说出来  ]   [ 输入英文...        ]      │  ← 语音 + 打字双通道
│                                                 │
└─────────────────────────────────────────────────┘
```

- **吉祥物 Pip**：🦉 emoji 放大到 64-80px，配圆角对话气泡；每次说话有轻微弹跳动画。
- **场景卡**：emoji 占卡片上半部（60px+），标题大字，点击有大按压反馈。
- **星星进度**：3 颗星，完成一轮点亮一颗；完成时撒花动画（用 AwAUI 动画/Motion 系统）。
- **反馈卡**：大号 ⭐⭐⭐ + "太棒啦！Great job! 🎉"，附 1 条温柔建议；答错显示 "再试一次，你可以的！💪"。

## 5. 内容设计（首批 3 个场景 × 3 轮）

| 场景 | emoji | 轮次主题 | 示例台词 | 目标词数 |
|---|---|---|---|---|
| 学校的一天 | 🏫 | 1. 打招呼 2. 介绍老师 3. 说喜欢的课 | "Hi! I'm Pip. What's your name?" | 4-8 |
| 我的小狗 | 🐶 | 1. 有没有宠物 2. 描述颜色 3. 说它做什么 | "Do you have a pet?" | 4-8 |
| 生日聚会 | 🎂 | 1. 祝福 2. 描述蛋糕 3. 感谢 | "Happy birthday! How old are you?" | 4-8 |

内容原则：句子短（目标 4-8 词）、词汇童趣（dog/cake/school/friend）、中文释义简单直白、参考句型口语化。关键词组沿用 `KeywordGroup` 结构但改写为儿童词汇。

## 6. 评分与激励机制

- `CoachEngine.Evaluate` 内部保留现有关键词覆盖率 + 词数 + 多样性算法（保证确定性），但对外呈现：
  - 命中 ≥ 2 组关键词且词数达标 → ⭐⭐⭐ + "太棒啦！"
  - 命中 1 组 → ⭐⭐ + "很不错哦！"
  - 命中 0 组但词数够 → ⭐ + "再试试这么说：..."
  - 未达最低英文词数（2 词）→ 温柔提示重试，不点亮星星
- 完成 3 轮 → 集齐 3 星 + 徽章（🎉 派对之星 / 🐶 动物朋友 / 🏫 上学小达人）
- 全程不显示 "0-100 分"、"提升建议"、"下次重点复习" 等成人考核用语。

## 7. 错误处理与边界

- **语音不可用/识别失败**：自动显示打字输入框，提示"说出来更棒，打字也可以哦！"，不阻塞流程。
- **朗读失败**（如浏览器未授权）：静默降级为文字显示，不弹错误框吓到孩子。
- **ANSI/AOT 兼容**：语音服务实现不得使用反射或动态代码，保证 NativeAOT 可编译。
- **测试确定性**：无头测试统一注入 `NullSpeechService`；新增测试覆盖星星计算、场景数据、降级路径。

## 8. 测试计划

1. 保留现有测试基础设施与 42 个测试主体；新增星星等级断言测试（内部分数算法保留，旧测试可继续验证底层逻辑）。
2. 新增：3 个儿童场景数据校验（每场景 3 轮、词数合理、关键词非空）。
3. 新增：`ISpeechService` 降级逻辑测试（NullSpeechService 下 UI 仍可完整走完 3 轮）。
4. 端到端：浏览器端用 Playwright 打开发布页，验证场景选择→回答→星星→完成页；桌面端 AOT exe 启动 + 点击场景卡片 + 打字回答截图验证。

## 9. 交付顺序

1. 主题与视觉重做（含吉祥物、场景卡、星星进度、庆祝动画）
2. 内容重写（3 个场景）
3. 评分改为星星制 + 激励文案
4. `ISpeechService` 抽象 + 两端实现（先 TTS 后 ASR）
5. 测试适配与新增
6. 两端构建验证 + AOT 重新编译 + 浏览器发布验证

## 10. 明确排除（YAGNI）

- 不做家长模式/分数查看（已选纯星星方案）
- 不做 SVG 手绘角色动画（已选 emoji 方案）
- 不补齐剩余 3 个场景（本轮只做 3 个验证风格）
- 不做语音发音准确度评分（规则引擎无法评估发音）
- 不做本地 Whisper 模型集成（桌面端 ASR 可降级）
- 不做云同步、账号、持久化
