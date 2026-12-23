# Pip 英语伙伴 · 6-9 岁离线英语启蒙应用

> 🏆 参赛作品 —— **#AwAUI24H** AwAUI 24 小时 AI 造物赛

![首页](docs/screenshot-home.png)

**Pip 英语伙伴**（Pip English Partner）是一个面向 **6-9 岁儿童**的完全离线英语启蒙应用，基于 [AwAUI](https://awaui.com/) 0.3.3 + .NET 11 构建。孩子**不需要打字**：每轮对话给出一排大号彩色词块，孩子点一点拼出英文句子，点词块即可听到真人发音（系统离线 TTS）。答对得星星、撒花庆祝、收集徽章。

- **桌面端**（Windows 原生 AOT，单文件 14MB 免安装）+ **WebAssembly 浏览器端**，一套代码双端运行
- **100% 离线**：场景、评分、发音全部本地完成，无网络、无 API Key、无大模型
- **73 个自动化测试**（AwAUI.Headless 无头测试）全绿

## 为什么做这个

市面上英语启蒙应用要么要联网、要么要订阅、要么塞满广告。Pip 英语伙伴反其道而行：

- **零拼写压力**：6-9 岁孩子不识字/不会拼，手打英文句子不现实。点词拼句把"输出"变成"选择"，孩子只需要知道"这句话里有哪几个词"
- **音形对应**：点每个词块即朗读该单词，孩子在组句中自然建立"读音 ↔ 字形"的联结
- **鼓励式反馈**：没有 0-100 分、没有"提升建议"，只有星星、鼓励语、撒花和徽章

## 界面截图

| 场景选择 | 点词拼句 | 完成庆祝 |
|---|---|---|
| ![场景选择](docs/screenshot-home.png) | ![点词拼句](docs/screenshot-tiles.png) | ![完成庆祝](docs/screenshot-done.png) |

## 功能

- **3 个儿童场景 × 每场景 3 轮对话**：🏫 学校的一天、🐶 我的小狗、🎂 生日聚会
- **🦉 吉祥物 Pip**：大 emoji 头像 + 对话气泡 + 弹跳动画，每轮用英文+中文双语说话
- **点词拼句**：每轮自动生成打乱的词块（正确词 + 1 个干扰词，确定性生成可复现），点词即发声、可撤回、可重来
- **离线 TTS 发音**：桌面端 Windows PowerShell 子进程调用系统语音（AOT 兼容）；浏览器端 Web Speech API；点词块读单词、可读整句
- **星星激励**：按关键词命中给 1-3 星，完成 3 轮撒花庆祝并颁发场景徽章（上学小达人/动物好朋友/派对之星）
- **圆润儿童字体**：内置站酷快乐体（中文）+ Fredoka（英文），`ConfigureFonts` 显式注册，双端渲染一致
- **亮色儿童主题**：奶油白 + 暖橙 + 天蓝，大字号大按钮，全部触控目标 ≥ 48px
- **🏠 返回首页**：随时退出场景回到选择页，孩子不会"迷路"

## 运行步骤

**环境要求**：.NET SDK 10 或 11（[下载](https://dotnet.microsoft.com/download)）

```bash
# 1. 运行桌面端（Windows / macOS / Linux）
dotnet run --project src/EnglishPartner.Desktop/EnglishPartner.Desktop.csproj

# 2. 运行浏览器端（WebAssembly，需支持 WebGL2 的现代浏览器）
dotnet run --project src/EnglishPartner.Browser/EnglishPartner.Browser.csproj

# 3. 运行 73 个无头测试
dotnet test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj

# 4. 发布 Windows 原生 AOT 单文件（约 14MB，免安装双击运行）
dotnet publish src/EnglishPartner.Desktop/EnglishPartner.Desktop.csproj -c Release -r win-x64 -p:NativeAot=true -p:SizeOptimized=true -o publish
```

## 技术亮点

- **一套核心，双端运行**：UI、状态机、评分引擎全在共享核心库 `EnglishPartner`，桌面端与浏览器端只是两个"头项目"
- **确定性词块引擎**：`WordTileEngine` 用 FNV 哈希对 `场景:轮次|词块|序号` 排序打乱，同样输入永远得到同样布局——测试可复现、孩子复习时布局稳定
- **语音抽象层**：`ISpeechService` 接口 + 三种实现（桌面 PowerShell TTS / 浏览器 Web Speech / 无头测试 Null），核心 UI 零平台依赖
- **NativeAOT**：单文件 14MB、启动即开、无 .NET 运行时依赖；字体通过 `FontCollection.Register` 从嵌入资源注册（AwAUI 0.3.3 的 `@font-face` 只解析不消费，实测后改走 `ConfigureFonts` API）
- **AwAUI 特性运用**：`.awaui` 声明式组件 + `[State]`/`[Computed]` 响应式状态 + `Reactive.Batch` 事务化更新 + Tailwind CSS v4 + Shadcn 主题定制 + CSS 动画（Pip 弹跳/撒花）+ AwAUI.Headless 无头测试

## AI 工具

本项目由 **Claude Code**（Anthropic CLI 代理）辅助开发：设计讨论、TDD 实现、双阶段代码审查（规格合规 + 代码质量）、AOT 编译调试均与 AI 协作完成，人类负责产品决策与验收。

## 第三方素材声明

| 素材 | 来源 | 许可 |
|---|---|---|
| 站酷快乐体 `ZCOOLKuaiLe-Regular.ttf` | [Google Fonts](https://fonts.google.com/specimen/ZCOOL+KuaiLe) | SIL Open Font License 1.1 |
| Fredoka `Fredoka.ttf` | [Google Fonts](https://fonts.google.com/specimen/Fredoka) | SIL Open Font License 1.1 |
| AwAUI 0.3.3 | NuGet `AwAUI.*` | 见官方仓库 |
| 系统语音 | Windows SAPI（Microsoft Zira/Huihui） | 随 Windows 分发 |

## 目录结构

```text
EnglishPartner/
├── EnglishPartner.slnx
├── src/
│   ├── EnglishPartner/                 # 跨端共享核心（UI、模型、数据、词块/评分/星星引擎）
│   │   ├── Pages/MainPage.awaui        # 主页面状态机（场景选择 / 会话 / 完成）
│   │   ├── Components/                 # MascotBubble / WordTilesView / KidsScenarioCard / ...
│   │   ├── Data/KidsScenarioLibrary.cs # 3 个儿童场景 × 3 轮
│   │   ├── Services/                   # WordTileEngine / KidsAnswerEvaluator / StarEngine / ISpeechService
│   │   ├── Assets/Fonts/               # 内置圆体字库（嵌入资源）
│   │   └── Styles/app.css              # 亮色儿童主题 + 排版体系
│   ├── EnglishPartner.Desktop/         # Windows/macOS/Linux 桌面端（含 speak.ps1 离线 TTS）
│   └── EnglishPartner.Browser/         # WebAssembly 浏览器端（含 speech-bridge.js）
└── tests/EnglishPartner.Tests/         # 73 个 AwAUI.Headless 无头测试
```

## 许可

代码 MIT；字体各自遵循 SIL OFL 1.1。
