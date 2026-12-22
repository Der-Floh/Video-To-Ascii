using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal sealed record FrameFormat(CellSize Size, FrameRate FrameRate, CellColors Colors);
