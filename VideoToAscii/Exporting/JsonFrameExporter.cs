using System.Text.Encodings.Web;
using System.Text.Json;

using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal sealed class JsonFrameExporter : IFrameExporter
{
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = true,
        IndentCharacter = '\t',
        IndentSize = 1,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly Stream _output;
    private readonly Utf8JsonWriter _json;
    private readonly AnsiRowEncoder _rows;

    public JsonFrameExporter(Stream output, CellColors colors)
    {
        _output = output;
        _json = new Utf8JsonWriter(output, WriterOptions);
        _rows = new AnsiRowEncoder(colors);
        _json.WriteStartArray();
    }

    public void Write(AsciiFrame frame)
    {
        _json.WriteStartArray();

        for (var row = 0; row < frame.Size.Rows; row++)
            _json.WriteStringValue(_rows.Encode(frame.Row(row)));

        _json.WriteEndArray();
        _json.Flush();
    }

    public void Dispose()
    {
        _json.WriteEndArray();
        _json.Dispose();
        _output.Dispose();
    }
}
