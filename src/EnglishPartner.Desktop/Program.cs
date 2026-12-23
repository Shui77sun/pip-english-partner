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
            .ConfigureFonts(KidsFonts.Register)
#if DEBUG
            // DevTools 只进 Debug 构建（见 csproj），Release 与发布输出里没有它：
            // F12 拾取元素，Ctrl+Shift+I / Cmd+Option+I 开关面板，--devtools 启动即打开
            .UseDevToolsPanel()
#endif
            .RunApplication(app, args);
    }
}
