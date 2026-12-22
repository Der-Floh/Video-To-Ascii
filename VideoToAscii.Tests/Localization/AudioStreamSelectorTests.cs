using VideoToAscii.Localization;
using VideoToAscii.Models;

namespace VideoToAscii.Tests.Localization;

public sealed class AudioStreamSelectorTests
{
    private static readonly AudioStreamInfo Unlabeled = new(1, null, false);
    private static readonly AudioStreamInfo EnglishDefault = new(2, "eng", true);
    private static readonly AudioStreamInfo German = new(3, "ger", false);

    [Theory]
    [InlineData("de", 3)]
    [InlineData("deu", 3)]
    [InlineData("en", 2)]
    [InlineData("fr", 2)]
    [InlineData(null, 2)]
    public void Prefers_the_system_language_then_the_default(string? systemLanguage, int expectedIndex)
    {
        var selector = new AudioStreamSelector(new FixedLanguage(systemLanguage));

        Assert.Equal(expectedIndex, selector.Select([Unlabeled, EnglishDefault, German])?.Index);
    }

    [Fact]
    public void Uses_the_first_stream_if_nothing_else_fits()
    {
        var selector = new AudioStreamSelector(new FixedLanguage("ja"));

        Assert.Equal(Unlabeled, selector.Select([Unlabeled, German]));
        Assert.Null(selector.Select([]));
    }

    [Theory]
    [InlineData("de", "ger", true)]
    [InlineData("GER", "deu", true)]
    [InlineData("zh", "chi", true)]
    [InlineData("en", "eng", true)]
    [InlineData("en", "ger", false)]
    [InlineData("und", "eng", false)]
    public void Compares_all_iso_639_forms(string first, string second, bool expected) =>
        Assert.Equal(expected, LanguageCodes.AreSameLanguage(first, second));

    private sealed record FixedLanguage(string? Code) : ISystemLanguage;
}
