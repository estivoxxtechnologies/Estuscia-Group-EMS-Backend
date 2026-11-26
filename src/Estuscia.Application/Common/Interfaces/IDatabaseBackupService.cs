namespace Estuscia.Application.Common.Interfaces;

public interface IDatabaseBackupService
{
    Task<DatabaseBackupResult> StartBackupAsync(
        int? userId,
        CancellationToken cancellationToken = default);

    Task<DatabaseBackupResult?> GetBackupStatusAsync(
        int backupId,
        CancellationToken cancellationToken = default);

    Task<List<DatabaseBackupResult>> GetBackupHistoryAsync(
        CancellationToken cancellationToken = default);

    Task<string?> GetDownloadUrlAsync(
        int backupId,
        CancellationToken cancellationToken = default);
}

public class DatabaseBackupResult
{
    public int Id { get; set; }

    public int? RdsTaskId { get; set; }

    public string DatabaseName { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int ProgressPercent { get; set; }

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public long? FileSizeBytes { get; set; }

    public string? ErrorMessage { get; set; }

    public bool IsFileAvailable { get; set; }

    public string? DownloadUrl { get; set; }
}