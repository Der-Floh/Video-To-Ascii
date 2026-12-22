using VideoToAscii.Models;

namespace VideoToAscii.Localization;

internal sealed class AudioStreamSelector(ISystemLanguage systemLanguage)
{
    public AudioStreamInfo? Select(IReadOnlyList<AudioStreamInfo> streams) =>
        streams.FirstOrDefault(IsInSystemLanguage)
        ?? streams.FirstOrDefault(stream => stream.IsDefault)
        ?? streams.FirstOrDefault();

    private bool IsInSystemLanguage(AudioStreamInfo stream) =>
        stream.Language is { } language
        && systemLanguage.Code is { } preferred
        && LanguageCodes.AreSameLanguage(language, preferred);
}
