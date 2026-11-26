using Estuscia.Domain.Common;

namespace Estuscia.Domain.Entities;

public class DatabaseBackupHistory : BaseEntity
{
    public string DatabaseName { get; set; } = "EstusciaEMS";

    public int? RdsTaskId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string S3ObjectKey { get; set; } = string.Empty;

    // QUEUED, CREATED, IN_PROGRESS, SUCCESS, FAILED, ERROR, CANCELLED
    public string Status { get; set; } = "QUEUED";

    public int ProgressPercent { get; set; }

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public long? FileSizeBytes { get; set; }

    public string? ErrorMessage { get; set; }

    public bool IsFileAvailable { get; set; } = false;
}