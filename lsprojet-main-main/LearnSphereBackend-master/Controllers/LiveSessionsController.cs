using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyProject.Api.Data;
using MyProject.Api.Models;
using MyProject.Api.Services.Interfaces;

namespace MyProject.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LiveSessionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IFileUploadService _fileUpload;

    public LiveSessionsController(AppDbContext db, IFileUploadService fileUpload)
    {
        _db = db;
        _fileUpload = fileUpload;
    }

    /// <summary>Get all active and upcoming live sessions.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var now = DateTime.UtcNow;
        var sessions = await _db.LiveSessions
            .Where(ls => ls.EndTime > now)
            .OrderBy(ls => ls.StartTime)
            .ToListAsync();
        return Ok(sessions);
    }

    /// <summary>Get a single live session by id.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var session = await _db.LiveSessions.FindAsync(id);
        if (session == null) return NotFound();
        return Ok(session);
    }

    /// <summary>Admin: Create a live session.</summary>
    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromForm] LiveSessionCreateDto dto)
    {
        string videoUrl = dto.VideoUrl ?? "";
        string thumbnailUrl = dto.ThumbnailUrl ?? "";

        if (dto.VideoFile != null)
        {
            var result = await _fileUpload.UploadFileAsync(dto.VideoFile, "video", dto.CourseId);
            if (!result.success) return BadRequest(new { error = result.error });
            videoUrl = result.fileUrl!;
        }

        if (dto.ThumbnailFile != null)
        {
            var result = await _fileUpload.UploadFileAsync(dto.ThumbnailFile, "image", dto.CourseId);
            if (!result.success) return BadRequest(new { error = result.error });
            thumbnailUrl = result.fileUrl!;
        }

        var session = new LiveSession
        {
            Title = dto.Title,
            Description = dto.Description,
            VideoUrl = videoUrl,
            ThumbnailUrl = thumbnailUrl,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            CourseId = dto.CourseId,
            UpdatedAt = DateTime.UtcNow
        };

        _db.LiveSessions.Add(session);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    /// <summary>Admin: Update a live session.</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, [FromForm] LiveSessionUpdateDto dto)
    {
        var existing = await _db.LiveSessions.FindAsync(id);
        if (existing == null) return NotFound();

        if (dto.VideoFile != null)
        {
            var result = await _fileUpload.UploadFileAsync(dto.VideoFile, "video", dto.CourseId);
            if (!result.success) return BadRequest(new { error = result.error });
            existing.VideoUrl = result.fileUrl!;
        }
        else if (dto.VideoUrl != null)
        {
            existing.VideoUrl = dto.VideoUrl;
        }

        if (dto.ThumbnailFile != null)
        {
            var result = await _fileUpload.UploadFileAsync(dto.ThumbnailFile, "image", dto.CourseId);
            if (!result.success) return BadRequest(new { error = result.error });
            existing.ThumbnailUrl = result.fileUrl!;
        }
        else if (dto.ThumbnailUrl != null)
        {
            existing.ThumbnailUrl = dto.ThumbnailUrl;
        }

        existing.Title = dto.Title;
        existing.Description = dto.Description;
        existing.StartTime = dto.StartTime;
        existing.EndTime = dto.EndTime;
        existing.CourseId = dto.CourseId;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(existing);
    }

    /// <summary>Admin: Delete a live session.</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var session = await _db.LiveSessions.FindAsync(id);
        if (session == null) return NotFound();

        // Optional: delete files from disk
        if (!string.IsNullOrWhiteSpace(session.VideoUrl))
            await _fileUpload.DeleteFileAsync(session.VideoUrl);
        if (!string.IsNullOrWhiteSpace(session.ThumbnailUrl))
            await _fileUpload.DeleteFileAsync(session.ThumbnailUrl);

        _db.LiveSessions.Remove(session);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public class LiveSessionCreateDto
{
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? VideoUrl { get; set; }
    public IFormFile? VideoFile { get; set; }
    public string? ThumbnailUrl { get; set; }
    public IFormFile? ThumbnailFile { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int? CourseId { get; set; }
}

public class LiveSessionUpdateDto : LiveSessionCreateDto { }
