using VideoToAscii.Models;

namespace VideoToAscii.Services;

internal interface IExportService
{
    Task<ExportReport> ExportAsync(ExportOptions options, IProgress<double> progress, CancellationToken cancellationToken);
}
