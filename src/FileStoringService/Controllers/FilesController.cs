using FileStoringService.Data;
using FileStoringService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedModels.DTOs;

namespace FileStoringService.Controllers;

/// <summary>
/// Контроллер для управления файлами работ студентов
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly FileStoringDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<FilesController> _logger;

    public FilesController(
        FileStoringDbContext context,
        IFileStorageService fileStorageService,
        ILogger<FilesController> logger)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Загрузить работу студента
    /// </summary>
    /// <param name="request">Данные работы (имя студента, ID задания, файл)</param>
    /// <returns>Информация о загруженной работе</returns>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(WorkResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadWork([FromForm] SubmitWorkRequest request)
    {
        if (request.File == null || request.File.Length == 0)
        {
            return BadRequest("File is required");
        }

        try
        {
            var work = new SharedModels.Models.Work
            {
                Id = Guid.NewGuid(),
                StudentName = request.StudentName,
                AssignmentId = request.AssignmentId,
                SubmittedAt = DateTime.UtcNow,
                FileName = request.File.FileName
            };

            work.FilePath = await _fileStorageService.SaveFileAsync(request.File, work.Id);

            _context.Works.Add(work);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Work uploaded: {WorkId} by {StudentName} for {AssignmentId}",
                work.Id, work.StudentName, work.AssignmentId);

            var response = new WorkResponse
            {
                Id = work.Id,
                StudentName = work.StudentName,
                AssignmentId = work.AssignmentId,
                SubmittedAt = work.SubmittedAt,
                FileName = work.FileName
            };

            return CreatedAtAction(nameof(GetWork), new { id = work.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading work");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Получить информацию о работе
    /// </summary>
    /// <param name="id">Идентификатор работы</param>
    /// <returns>Информация о работе</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(WorkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWork(Guid id)
    {
        var work = await _context.Works.FindAsync(id);
        if (work == null)
        {
            return NotFound();
        }

        var response = new WorkResponse
        {
            Id = work.Id,
            StudentName = work.StudentName,
            AssignmentId = work.AssignmentId,
            SubmittedAt = work.SubmittedAt,
            FileName = work.FileName
        };

        return Ok(response);
    }

    /// <summary>
    /// Скачать файл работы
    /// </summary>
    /// <param name="id">Идентификатор работы</param>
    /// <returns>Файл работы</returns>
    [HttpGet("{id}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadFile(Guid id)
    {
        var work = await _context.Works.FindAsync(id);
        if (work == null || !System.IO.File.Exists(work.FilePath))
        {
            return NotFound();
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(work.FilePath);
        return File(fileBytes, "application/octet-stream", work.FileName);
    }

    /// <summary>
    /// Получить все работы по заданию
    /// </summary>
    /// <param name="assignmentId">Идентификатор задания</param>
    /// <returns>Список работ по заданию</returns>
    [HttpGet("assignment/{assignmentId}")]
    [ProducesResponseType(typeof(List<WorkResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWorksByAssignment(string assignmentId)
    {
        var works = await _context.Works
            .Where(w => w.AssignmentId == assignmentId)
            .OrderBy(w => w.SubmittedAt)
            .ToListAsync();

        var response = works.Select(w => new WorkResponse
        {
            Id = w.Id,
            StudentName = w.StudentName,
            AssignmentId = w.AssignmentId,
            SubmittedAt = w.SubmittedAt,
            FileName = w.FileName
        }).ToList();

        return Ok(response);
    }
}
