using System;
using System.IO;
using Xunit;

namespace EnglishPartner.Tests;

public sealed class KidsAssetsTests
{
    [Fact]
    public void Kids_fonts_are_bundled_in_core_project()
    {
        string projectDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "EnglishPartner"));
        Assert.True(File.Exists(Path.Combine(projectDir, "Assets", "Fonts", "ZCOOLKuaiLe-Regular.ttf")));
        Assert.True(File.Exists(Path.Combine(projectDir, "Assets", "Fonts", "Fredoka.ttf")));
    }

    [Fact]
    public void Css_declares_kids_font_family_and_fonts_are_registered()
    {
        string css = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "EnglishPartner", "Styles", "app.css")));
        Assert.Contains("KidsEnglish", css);
        Assert.Contains("KidsChinese", css);
        Assert.Contains("font-family:", css);

        // 验证字体确实被注册到 AwAUI FontCollection（而非只存在 CSS 字符串）
        var assembly = typeof(EnglishPartner.App).Assembly;
        Assert.NotNull(assembly.GetManifestResourceStream("EnglishPartner.Assets.Fonts.Fredoka.ttf"));
        Assert.NotNull(assembly.GetManifestResourceStream("EnglishPartner.Assets.Fonts.ZCOOLKuaiLe-Regular.ttf"));

        var fonts = new AwAUI.Text.FontCollection();
        KidsFonts.Register(fonts);
        Assert.Contains("KidsEnglish", fonts.FamilyNames);
        Assert.Contains("KidsChinese", fonts.FamilyNames);
        Assert.NotNull(fonts.Match(new AwAUI.Text.FontQuery("KidsEnglish")));
        Assert.NotNull(fonts.Match(new AwAUI.Text.FontQuery("KidsChinese")));

        foreach (var (resource, alias) in new[] {
            ("EnglishPartner.Assets.Fonts.Fredoka.ttf", "KidsEnglish"),
            ("EnglishPartner.Assets.Fonts.ZCOOLKuaiLe-Regular.ttf", "KidsChinese") })
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            AwAUI.Graphics.Text.FontDescriptor? desc = new(alias, AwAUI.Graphics.Text.FontWeight.Normal,
                AwAUI.Graphics.Text.FontStyle.Normal, AwAUI.Graphics.Text.FontStretch.Normal);
            var reg = fonts.Register(AwAUI.Text.FontSource.FromMemory(ms.ToArray()), in desc);
            Assert.Contains(reg.Descriptors, d => d.FamilyName == alias);
        }
    }
}
