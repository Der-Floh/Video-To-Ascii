using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Services;

internal sealed class ExportService(IMediaRepository repository) : IExportService
{
    public async Task ExportAsync(ExportOptions options, CancellationToken cancellationToken)
    {
        await repository.GetInfoAsync(options.FilePath, cancellationToken);
        throw new VideoToAsciiException("Export is not available yet.");
    }
}
