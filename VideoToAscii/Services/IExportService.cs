using VideoToAscii.Models;

namespace VideoToAscii.Services;

internal interface IExportService
{
    Task ExportAsync(ExportOptions options, CancellationToken cancellationToken);
}
