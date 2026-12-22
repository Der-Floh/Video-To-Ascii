using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal interface IPlayerInput
{
    void StartListening();

    bool TryRead([NotNullWhen(true)] out PlayerCommand? command);
}
