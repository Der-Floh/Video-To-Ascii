using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal interface IFrameExporter : IDisposable
{
    void Write(AsciiFrame frame);
}
