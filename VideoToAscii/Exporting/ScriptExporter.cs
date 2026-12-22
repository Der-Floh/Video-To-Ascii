using System.Text;

using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal sealed class ScriptExporter : IFrameExporter
{
    private readonly Stream _output;
    private readonly AnsiRowEncoder _rows;
    private readonly byte[] _beforeFrame;
    private readonly byte[] _afterFrame;
    private readonly byte[] _footer;
    private readonly byte[] _newLine;

    public ScriptExporter(Stream output, ScriptTemplate template, CellColors colors)
    {
        _output = output;
        _rows = new AnsiRowEncoder(colors);
        _beforeFrame = Encode(template.BeforeFrame);
        _afterFrame = Encode(template.AfterFrame);
        _footer = Encode(template.Footer);
        _newLine = Encode(template.NewLine);

        if (template.HasByteOrderMark)
            _output.Write(Encoding.UTF8.Preamble);

        _output.Write(Encode(template.Header));

        byte[] Encode(string text) => Encoding.UTF8.GetBytes(text.ReplaceLineEndings(template.NewLine));
    }

    public void Write(AsciiFrame frame)
    {
        _output.Write(_beforeFrame);

        for (var row = 0; row < frame.Size.Rows; row++)
        {
            if (row > 0)
                _output.Write(_newLine);

            _output.Write(_rows.Encode(frame.Row(row)));
        }

        _output.Write(_afterFrame);
    }

    public void Dispose()
    {
        _output.Write(_footer);
        _output.Dispose();
    }
}
