namespace VideoToAscii.Exporting;

internal interface IFrameExporterFactory
{
    IFrameExporter Create(string path, FrameFormat format);
}
