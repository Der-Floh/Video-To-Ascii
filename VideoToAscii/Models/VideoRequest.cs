namespace VideoToAscii.Models;

internal sealed record VideoRequest(PixelSize Size, FrameRate FrameRate, TimeSpan Start, bool UseHardwareDecoding);
