using Estuscia.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estuscia.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "super_admin")]
public class DatabaseBackupController : ControllerBase
{
    private readonly IDatabaseBackupService _backupService;

    public DatabaseBackupController(
        IDatabaseBackupService backupService)
    {
        _backupService = backupService;
    }

    // POST: api/DatabaseBackup
    // Start a full database backup.

    [HttpPost]
    public async Task<IActionResult> StartBackup(
        CancellationToken cancellationToken)
    {
        try
        {
            int? userId = int.TryParse(
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                out int parsedUserId)
                ? parsedUserId
                : null;

            var result = await _backupService.StartBackupAsync(
                userId,
                cancellationToken);

            return Accepted(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new
            {
                message = "Unable to start the database backup. Check the server logs."
            });
        }
    }

    // GET: api/DatabaseBackup
    // Retrieve backup history.

    [HttpGet]
    public async Task<IActionResult> GetHistory(
        CancellationToken cancellationToken)
    {
        var history = await _backupService.GetBackupHistoryAsync(
            cancellationToken);

        return Ok(history);
    }

    // GET: api/DatabaseBackup/5
    // Retrieve task progress and status.

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetStatus(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _backupService.GetBackupStatusAsync(
            id,
            cancellationToken);

        if (result == null)
        {
            return NotFound(new
            {
                message = "Backup record not found."
            });
        }

        return Ok(result);
    }

    // GET: api/DatabaseBackup/5/download
    // Generate a temporary download URL.

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(
        int id,
        CancellationToken cancellationToken)
    {
        var url = await _backupService.GetDownloadUrlAsync(
            id,
            cancellationToken);

        if (url == null)
        {
            return Conflict(new
            {
                message = "The backup is not ready for download."
            });
        }

        return Ok(new
        {
            downloadUrl = url
        });
    }
}