using System.Text.Encodings.Web;
using System.Text.Json;

using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Exporting;

internal sealed class CastFrameExporter : IFrameExporter
{
    private const int FormatVersion = 2;

    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Stream _output;
    private readonly Utf8JsonWriter _json;
    private readonly AnsiFrameEncoder _encoder;
    private readonly FrameRate _frameRate;
    private long _frameIndex;

    public CastFrameExporter(Stream output, FrameFormat format)
    {
        _output = output;
        _json = new Utf8JsonWriter(output, WriterOptions);
        _encoder = new AnsiFrameEncoder(new FrameLayout(default, format.Size, Left: 0, Top: 0), format.Colors);
        _frameRate = format.FrameRate;

        WriteHeader(format.Size);
        WriteOutputEvent("\e[?25l\e[2J"u8);
    }

    public void Write(AsciiFrame frame)
    {
        WriteOutputEvent(_encoder.EncodeChanges(frame, ColorTolerance.Unnoticeable));
        _frameIndex++;
    }

    public void Dispose()
    {
        WriteOutputEvent("\e[0m\e[?25h"u8);
        _json.Dispose();
        _output.Dispose();
    }

    private void WriteHeader(CellSize size)
    {
        _json.WriteStartObject();
        _json.WriteNumber("version"u8, FormatVersion);
        _json.WriteNumber("width"u8, size.Columns);
        _json.WriteNumber("height"u8, size.Rows);
        _json.WriteEndObject();
        EndLine();
    }

    private void WriteOutputEvent(ReadOnlySpan<byte> terminalOutput)
    {
        _json.WriteStartArray();
        _json.WriteNumberValue(Math.Round(_frameRate.TimeOf(_frameIndex).TotalSeconds, digits: 6));
        _json.WriteStringValue("o"u8);
        _json.WriteStringValue(terminalOutput);
        _json.WriteEndArray();
        EndLine();
    }

    private void EndLine()
    {
        _json.Flush();
        _output.Write("\n"u8);
        _json.Reset();
    }
}
