using Amazon.S3;
using Amazon.S3.Model;
using Estuscia.Application.Common.Interfaces;
using Estuscia.Domain.Entities;
using Estuscia.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace Estuscia.Infrastructure.Services;

public sealed class DatabaseBackupService : IDatabaseBackupService
{
    private const string DatabaseName = "EstusciaEMS";
    private const string BackupPrefix = "ems-database-backups/";

    private readonly AppDbContext _db;
    private readonly IAmazonS3 _s3;
    private readonly IConfiguration _configuration;
    private readonly string _connectionString;
    private readonly string _bucketName;

    public DatabaseBackupService(
        AppDbContext db,
        IAmazonS3 s3,
        IConfiguration configuration)
    {
        _db = db;
        _s3 = s3;
        _configuration = configuration;

        _connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        _bucketName =
            configuration["AWS:S3:BucketName"]
            ?? throw new InvalidOperationException(
                "AWS S3 bucket name is not configured.");
    }

    public async Task<DatabaseBackupResult> StartBackupAsync(
        int? userId,
        CancellationToken cancellationToken = default)
    {
        // Prevent two full backups from being started simultaneously.
        bool activeBackup = await _db.DatabaseBackupHistories
            .AnyAsync(x =>
                x.Status == "QUEUED" ||
                x.Status == "CREATED" ||
                x.Status == "IN_PROGRESS",
                cancellationToken);

        if (activeBackup)
        {
            throw new InvalidOperationException(
                "A database backup is already running.");
        }

        string fileName =
            $"EstusciaEMS_Full_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.bak";

        string s3Key = BackupPrefix + fileName;

        var history = new DatabaseBackupHistory
        {
            DatabaseName = DatabaseName,
            FileName = fileName,
            S3ObjectKey = s3Key,
            Status = "QUEUED",
            ProgressPercent = 0,
            StartedAtUtc = DateTime.UtcNow,
            IsFileAvailable = false
        };

        _db.DatabaseBackupHistories.Add(history);

        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();

            command.CommandText = @"
                EXEC msdb.dbo.rds_backup_database
                    @source_db_name = @databaseName,
                    @s3_arn_to_backup_to = @s3Arn,
                    @overwrite_s3_backup_file = 0,
                    @type = 'FULL',
                    @enable_bucket_default_encryption = 1;
            ";

            command.CommandTimeout = 60;

            command.Parameters.Add(
                new SqlParameter("@databaseName", SqlDbType.NVarChar, 128)
                {
                    Value = DatabaseName
                });

            command.Parameters.Add(
                new SqlParameter("@s3Arn", SqlDbType.NVarChar, 2048)
                {
                    Value = $"arn:aws:s3:::{_bucketName}/{s3Key}"
                });

            int? taskId = null;

            await using (var reader =
                await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    int ordinal = reader.GetOrdinal("task_id");

                    if (!reader.IsDBNull(ordinal))
                    {
                        taskId = Convert.ToInt32(reader.GetValue(ordinal));
                        break;
                    }
                }
            }

            if (!taskId.HasValue)
            {
                throw new InvalidOperationException(
                    "Amazon RDS did not return a backup task ID.");
            }

            history.RdsTaskId = taskId.Value;
            history.Status = "CREATED";

            await _db.SaveChangesAsync(cancellationToken);

            return Map(history);
        }
        catch (Exception ex)
        {
            history.Status = "FAILED";
            history.ErrorMessage = LimitError(ex.Message);
            history.CompletedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            throw;
        }
    }

    public async Task<DatabaseBackupResult?> GetBackupStatusAsync(
        int backupId,
        CancellationToken cancellationToken = default)
    {
        var history = await _db.DatabaseBackupHistories
            .FirstOrDefaultAsync(
                x => x.Id == backupId,
                cancellationToken);

        if (history == null)
            return null;

        if (history.RdsTaskId.HasValue &&
            (history.Status == "CREATED" ||
             history.Status == "IN_PROGRESS"))
        {
            await RefreshTaskStatusAsync(
                history,
                cancellationToken);
        }

        return Map(history);
    }

    private async Task RefreshTaskStatusAsync(
        DatabaseBackupHistory history,
        CancellationToken cancellationToken)
    {
        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();

        command.CommandText = @"
            EXEC msdb.dbo.rds_task_status
                @db_name = @databaseName,
                @task_id = @taskId;
        ";

        command.CommandTimeout = 30;

        command.Parameters.Add(
            new SqlParameter("@databaseName", SqlDbType.NVarChar, 128)
            {
                Value = history.DatabaseName
            });

        command.Parameters.Add(
            new SqlParameter("@taskId", SqlDbType.Int)
            {
                Value = history.RdsTaskId!.Value
            });

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return;

        string lifecycle = ReadString(reader, "lifecycle") ?? "CREATED";

        int progress = ReadInt(reader, "% complete") ?? 0;

        string? taskInfo = ReadString(reader, "task_info");

        history.ProgressPercent = Math.Clamp(progress, 0, 100);

        switch (lifecycle.ToUpperInvariant())
        {
            case "CREATED":
                history.Status = "CREATED";
                break;

            case "IN_PROGRESS":
                history.Status = "IN_PROGRESS";
                break;

            case "SUCCESS":
                history.Status = "SUCCESS";
                history.ProgressPercent = 100;
                history.CompletedAtUtc = DateTime.UtcNow;
                break;

            case "ERROR":
                history.Status = "ERROR";
                history.ErrorMessage = LimitError(taskInfo);
                history.CompletedAtUtc = DateTime.UtcNow;
                break;

            case "CANCELLED":
                history.Status = "CANCELLED";
                history.CompletedAtUtc = DateTime.UtcNow;
                break;

            case "CANCEL_REQUESTED":
                history.Status = "CANCEL_REQUESTED";
                break;

            default:
                history.Status = lifecycle;
                break;
        }

        await reader.CloseAsync();

        if (history.Status == "SUCCESS")
        {
            try
            {
                var metadata = await _s3.GetObjectMetadataAsync(
                    _bucketName,
                    history.S3ObjectKey,
                    cancellationToken);

                history.FileSizeBytes = metadata.ContentLength;
                history.IsFileAvailable = true;
            }
            catch (AmazonS3Exception ex)
            {
                history.IsFileAvailable = false;
                history.ErrorMessage =
                    "Backup completed, but the S3 file could not be verified: "
                    + LimitError(ex.Message);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<DatabaseBackupResult>> GetBackupHistoryAsync(
        CancellationToken cancellationToken = default)
    {
        var records = await _db.DatabaseBackupHistories
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(Map).ToList();
    }

    public async Task<string?> GetDownloadUrlAsync(
        int backupId,
        CancellationToken cancellationToken = default)
    {
        var history = await _db.DatabaseBackupHistories
            .FirstOrDefaultAsync(
                x => x.Id == backupId,
                cancellationToken);

        if (history == null ||
            history.Status != "SUCCESS" ||
            !history.IsFileAvailable)
        {
            return null;
        }

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = history.S3ObjectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(30)
        };

        request.ResponseHeaderOverrides.ContentDisposition =
            $"attachment; filename=\"{history.FileName}\"";

        return _s3.GetPreSignedURL(request);
    }

    private static DatabaseBackupResult Map(
        DatabaseBackupHistory history)
    {
        return new DatabaseBackupResult
        {
            Id = history.Id,
            RdsTaskId = history.RdsTaskId,
            DatabaseName = history.DatabaseName,
            FileName = history.FileName,
            Status = history.Status,
            ProgressPercent = history.ProgressPercent,
            StartedAtUtc = history.StartedAtUtc,
            CompletedAtUtc = history.CompletedAtUtc,
            FileSizeBytes = history.FileSizeBytes,
            ErrorMessage = history.ErrorMessage,
            IsFileAvailable = history.IsFileAvailable
        };
    }

    private static string? ReadString(
        SqlDataReader reader,
        string column)
    {
        int ordinal;

        try
        {
            ordinal = reader.GetOrdinal(column);
        }
        catch (IndexOutOfRangeException)
        {
            return null;
        }

        return reader.IsDBNull(ordinal)
            ? null
            : Convert.ToString(reader.GetValue(ordinal));
    }

    private static int? ReadInt(
        SqlDataReader reader,
        string column)
    {
        int ordinal;

        try
        {
            ordinal = reader.GetOrdinal(column);
        }
        catch (IndexOutOfRangeException)
        {
            return null;
        }

        return reader.IsDBNull(ordinal)
            ? null
            : Convert.ToInt32(reader.GetValue(ordinal));
    }

    private static string? LimitError(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return null;

        return message.Length <= 2000
            ? message
            : message[..2000];
    }
}