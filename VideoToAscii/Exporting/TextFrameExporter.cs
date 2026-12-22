using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal sealed class TextFrameExporter(Stream output, CellColors colors) : IFrameExporter
{
    private readonly AnsiRowEncoder _rows = new(colors);

    public void Write(AsciiFrame frame)
    {
        for (var row = 0; row < frame.Size.Rows; row++)
        {
            output.Write(_rows.Encode(frame.Row(row)));
            output.Write("\n"u8);
        }

        output.Write("\n"u8);
    }

    public void Dispose() => output.Dispose();
}
