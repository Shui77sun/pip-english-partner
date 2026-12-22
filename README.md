# EnglishPartner · 离线英语口语陪练

EnglishPartner 是一个基于 [AwAUI](https://awaui.com/) 0.3.3 与 .NET 11 的跨平台英语口语练习应用。界面、交互和评分逻辑集中在共享核心项目中，当前提供**桌面端**（Windows / macOS / Linux）和 **WebAssembly 浏览器端**两个头项目。

应用完全离线运行：按场景逐轮给出陪练伙伴的英文台词与中文释义，用户输入英文回答后，由本地规则引擎给出评分、关键表达命中情况、改进建议和参考表达；完成三轮有效回答后生成本次练习总结。不依赖任何云端服务、API Key 或大模型。

## 功能

- **6 个练习场景、每个场景 3 轮对话**：日常寒暄（A1 · 日常）、餐厅点餐（A1 · 生活）、街头问路（A2 · 旅行）、酒店入住（A2 · 旅行）、求职面试（B1 · 职场）、看医生（A2 · 生活）。
- **场景信息与进度**：展示场景标题、级别、类别、练习目标、背景说明、当前轮次进度和对话消息。
- **按需提示**：可展开/收起当前轮关键表达、参考句型和提示。
- **本地教练反馈**：接受回答（计分并进入下一轮）或打回重试（不计分，可继续修改）；拒绝空输入、纯中文、不含英文单词和不足两个英文单词的回答。
- **评分与反馈卡**：`0–100` 综合得分（关键表达覆盖率、句长、用词多样性和长度目标），等级评价（`出色` / `不错` / `继续加油` / `需要练习`），`已用到` 和 `可补上` 关键表达、最多 4 条提升建议（含常见语法和礼貌表达提醒）、低分时的参考表达。
- **练习总结**：平均分、完成轮次、总词数、本场景关键表达、下次重点复习项和总结评语。
- **完整练习流程**：选择场景、重新开始、完成后“再练一次”或切换到“下一个场景”；切换场景会重置当前练习状态。
- **中文界面与跨端自适应布局**：使用 AwAUI Shadcn 主题与 Lucide 图标；浏览器端内置简体中文字体回退，避免无系统中文字体时出现方框字。
- **纯离线、确定性评测**：同样输入始终得到同样反馈，适合无网络环境与自动化测试。

## 目录结构

```text
EnglishPartner/
├── EnglishPartner.slnx
├── Directory.Build.props
├── README.md
├── src/
│   ├── EnglishPartner/                 # 跨端共享核心（UI、模型、数据、规则引擎）
│   │   ├── App.cs                      # Application 入口、窗口标题/尺寸、主题注册
│   │   ├── Pages/MainPage.awaui        # 主页面与交互状态机
│   │   ├── Components/                 # ScenarioCard / ChatMessageView / FeedbackCard / SessionSummaryCard
│   │   ├── Models/                     # Scenario / Conversation 数据模型
│   │   ├── Data/ScenarioLibrary.cs     # 6 个场景 × 3 轮数据
│   │   ├── Services/CoachEngine.cs     # 英文回答评测与总结
│   │   └── Styles/app.css
│   ├── EnglishPartner.Desktop/         # Windows / macOS / Linux 桌面端头项目
│   └── EnglishPartner.Browser/         # WebAssembly 浏览器端头项目（含 wwwroot 中文字体）
└── tests/
    └── EnglishPartner.Tests/           # AwAUI.Headless 无头测试（xUnit）
```

## 环境与依赖

本仓库在当前环境使用 **.NET SDK 11.0.101**（目标框架 `net11.0` / `net11.0-browser`），NuGet 包为 AwAUI `0.3.3`（`AwAUI`、`AwAUI.Markup`、`AwAUI.Shadcn`、`AwAUI.Tailwind`、`AwAUI.Icons.Lucide`、`AwAUI.Browser.App`、`AwAUI.Desktop.App`、`AwAUI.DevTools`、`AwAUI.Headless`）。依赖已还原到本地缓存。

当前机器使用工作区内的本地 .NET 安装与缓存，执行 `dotnet` 命令前需要设置：

```bash
export HOME=/home/octo/workspace/.home
export DOTNET_ROOT=/home/octo/workspace/.dotnet
export PATH=/home/octo/workspace/.dotnet:$PATH
export DOTNET_CLI_HOME=/home/octo/workspace/.dotnet-home
export NUGET_PACKAGES=/home/octo/workspace/.nuget/packages
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
```

> 在已有 .NET 11 SDK 的普通开发机上，只需要 PATH 中存在 `dotnet`，无需设置上面的工作区路径。

## 构建、运行与测试

```bash
# 构建整个解决方案（核心库 + 桌面端 + 浏览器端 + 测试）
dotnet build EnglishPartner.slnx

# 运行无头测试
dotnet test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj

# 运行桌面端（默认优先 GPU，失败自动回退软件渲染；可加 --software 强制软件渲染）
dotnet run --project src/EnglishPartner.Desktop/EnglishPartner.Desktop.csproj

# 运行浏览器端源码（开发模式；当前环境缺少 wasm-tools workload，仍可构建）
dotnet run --project src/EnglishPartner.Browser/EnglishPartner.Browser.csproj

# 发布浏览器端静态站点
dotnet publish src/EnglishPartner.Browser/EnglishPartner.Browser.csproj -c Release -o out
# 本地提供静态访问（在 Octopus 预览环境中需绑定 0.0.0.0）
python3 -m http.server 8080 --bind 0.0.0.0 --directory out/wwwroot
```

浏览器端首次发布/运行建议安装 `wasm-tools` 以启用程序集裁剪与压缩优化：

```bash
dotnet workload install wasm-tools
```

## 支持平台

| 端 | 平台 / 运行环境 | 说明 |
|---|---|---|
| 桌面端（`EnglishPartner.Desktop`） | Windows、macOS、Linux | AwAUI 原生桌面后端；优先 GPU 渲染，自动回退到软件渲染；`--software` 可强制软件渲染。`App.cs` 中窗口为 `1040 × 700`，标题 `EnglishPartner`。 |
| 浏览器端（`EnglishPartner.Browser`） | 支持 WebGL2 的现代浏览器（WebAssembly） | AwAUI Browser 后端，默认 WebGL2 渲染；地址加 `?renderer=software` 可强制软件渲染。发布产物为纯静态文件。 |

AwAUI 框架本身还支持 Android、iOS、HarmonyOS，但本解决方案当前只创建了桌面端与浏览器端头项目，尚未添加移动端头项目。

## 当前验证状态

以下为在当前 Linux 工作区、.NET SDK `11.0.101` 下实际验证的结果：

- `dotnet build EnglishPartner.slnx`：**构建成功，0 个警告、0 个错误**（包含 `EnglishPartner`、`EnglishPartner.Desktop`、`EnglishPartner.Browser`、`EnglishPartner.Tests`）。
- `dotnet test tests/EnglishPartner.Tests/EnglishPartner.Tests.csproj`：**42 个测试全部通过，0 失败，0 跳过**。覆盖场景数据校验、`CoachEngine` 评分与规则、以及 `MainPage` 无头渲染/交互（空输入校验、提示展开收起、拒绝后重试且轮次不变、三轮完成后显示总结并可进入下一个场景）。
- `dotnet publish src/EnglishPartner.Browser/EnglishPartner.Browser.csproj -c Release -o out`：**发布成功**，`out/wwwroot` 包含 `index.html`、`main.js`、`_framework`（含 `dotnet.native.*.wasm` 与 `EnglishPartner.*.wasm`）、`_content` 和中文字体。因当前环境未安装 `wasm-tools`，发布时提示“Publishing without optimizations”（未做体积优化，可先执行 `dotnet workload install wasm-tools` 后重新发布）。
- `dotnet workload list`：当前环境**未安装任何 workload**（因此无法使用 wasm-tools 优化）。
- **真实图形桌面与浏览器端到端验证**：当前环境没有显示服务器（无桌面/无浏览器/Xvfb），未运行桌面窗口或真实浏览器自动化 E2E；UI 行为通过 `AwAUI.Headless` 无头测试验证。
- **AwAUI 参考仓库**：`/home/octo/workspace/AwAUI` 保持为未修改的克隆（`HEAD` 为 `695cf6f`，工作区干净）。

### 字体说明

- 浏览器端在 `src/EnglishPartner.Browser/wwwroot/fonts/NotoSansSC-Regular.otf` 内置 Noto Sans SC Regular（约 8.0 MB，SIL Open Font License；来源：Google Noto CJK 官方仓库），并在 `EnglishPartner.Browser/Program.cs` 中启用 `.UseFallbackFont("fonts/NotoSansSC-Regular.otf")`。这样即使设备没有系统中文字体，浏览器也能渲染中文界面。
- 桌面端未额外内置中文字体文件，依赖系统字体回退；当前无头环境没有可用的图形窗口，未验证桌面端中文渲染。

## 已知限制

- **评测是规则启发式，不是语义理解或大模型**：`CoachEngine` 依据词表变体匹配、英文词数、关键词覆盖率、用词多样性和少量常见语法/礼貌表达检测评分；无法理解开放回答的真实语义、语境得体性或复杂语法。固定词表之外的近义表达可能被漏判，部分语法错误也可能未被识别。
- **纯文本输入**：没有语音识别（ASR）、语音合成（TTS）或发音评估，口语练习通过键盘输入英文完成。
- **固定内容**：仅内置 6 个场景、每场景 3 轮；暂无自定义场景、导入词库或自由对话。
- **无持久化**：刷新页面或重启应用后练习记录不保留；没有账号、排行榜或云同步。
- **浏览器端未做 wasm-tools 体积优化**：当前发布产物未启用 `wasm-tools` 裁剪优化，且内置中文字体使 `out/wwwroot/fonts` 占用约 21 MB（含 `.br` / `.gz` 预压缩副本，字体原文件约 8 MB）。
- **未做真实浏览器/桌面 E2E 自动化**：当前环境无浏览器与显示设备，仅完成编译、发布、无头测试与静态服务验证；真实设备上的鼠标/键盘交互、Canvas 绘制与视觉排版需要人工在目标浏览器/桌面确认。
- **移动端头项目未包含**：当前解决方案只构建桌面端与浏览器端。

## 后续可扩展方向

- 接入语音识别、语音合成与发音评分，形成真正的听说闭环；支持对话录音回放与跟读。
- 用可替换的 LLM 后端增强语义反馈与开放式对话，同时保留当前离线规则引擎作为无网络回退。
- 增加更多场景、难度梯度、随机轮换、自适应推荐和错题/生词本。
- 持久化学习进度（浏览器 localStorage / IndexedDB、桌面本地数据库）与用户档案。
- 添加 Android / iOS / HarmonyOS 头项目，复用现有核心 UI。
- 安装 `wasm-tools` 优化浏览器发布体积，增加 PWA/离线缓存；增加键盘操作、无障碍语义和移动端触控适配。
- 为浏览器端补充 Playwright 截图/交互 E2E，并为桌面端添加真实窗口冒烟测试与跨平台 CI。

## DevTools（仅 Debug 构建）

各平台头项目只在 Debug 配置引用 `AwAUI.DevTools`，Release 构建与发布输出中不包含它。

- 桌面端：`F12` 拾取元素，`Ctrl+Shift+I`（macOS 为 `Cmd+Option+I`）开关独立面板窗口。
- 浏览器端：面板停靠在画布内，点击右下角按钮或按 `Alt+Shift+D` 开关，地址加 `?devtools` 可随页面打开。
