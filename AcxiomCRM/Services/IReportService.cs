using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IReportService
{
    Task<(ReportPageViewModel? Model, bool Forbidden)> GenerateAsync(
        string reportType,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        string? ownerId,
        string sortOrder,
        int page,
        int pageSize = 15);

    Task<(byte[]? CsvBytes, string FileName, bool Forbidden)> ExportCsvAsync(
        string reportType,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        string? ownerId,
        string sortOrder);
}
