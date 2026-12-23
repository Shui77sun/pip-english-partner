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
    public void Css_declares_kids_font_face_and_font_family()
    {
        string css = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "EnglishPartner", "Styles", "app.css")));
        Assert.Contains("@font-face", css);
        Assert.Contains("KidsEnglish", css);
        Assert.Contains("KidsChinese", css);
        Assert.Contains("font-family:", css);
        Assert.Contains("Fredoka.ttf", css);
        Assert.Contains("ZCOOLKuaiLe-Regular.ttf", css);
    }
}
