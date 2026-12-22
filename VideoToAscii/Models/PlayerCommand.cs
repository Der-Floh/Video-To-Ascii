namespace VideoToAscii.Models;

internal closed record PlayerCommand;

internal sealed record TogglePause : PlayerCommand;

internal sealed record SeekBy(TimeSpan Offset) : PlayerCommand;

internal sealed record ChangeVolumeBy(int Difference) : PlayerCommand;

internal sealed record ToggleMute : PlayerCommand;

internal sealed record Quit : PlayerCommand;
