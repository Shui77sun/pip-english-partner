using System;
using System.IO;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace EnglishPartner;

/// <summary>把嵌入的圆体字库注册到 AwAUI FontCollection（@font-face 不被 AwAUI 0.3.3 消费）。</summary>
public static class KidsFonts
{
    public static void Register(FontCollection fonts)
    {
        RegisterOne(fonts, "EnglishPartner.Assets.Fonts.Fredoka.ttf", "KidsEnglish");
        RegisterOne(fonts, "EnglishPartner.Assets.Fonts.ZCOOLKuaiLe-Regular.ttf", "KidsChinese");
    }

    static void RegisterOne(FontCollection fonts, string resourceName, string alias)
    {
        using var stream = typeof(KidsFonts).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null) throw new InvalidOperationException($"Embedded font resource not found: {resourceName}");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        FontDescriptor? desc = new(alias, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal);
        fonts.Register(FontSource.FromMemory(ms.ToArray()), in desc);
    }
}
