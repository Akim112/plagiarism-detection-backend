using FileAnalysisService.Data;
using FileAnalysisService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedModels.DTOs;
using SharedModels.Models;

namespace FileAnalysisService.Controllers;

/// <summary>
/// Контроллер для анализа работ на плагиат
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly AnalysisDbContext _context;
    private readonly IPlagiarismAnalysisService _analysisService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AnalysisController> _logger;

    public AnalysisController(
        AnalysisDbContext context,
        IPlagiarismAnalysisService analysisService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<AnalysisController> logger)
    {
        _context = context;
        _analysisService = analysisService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Запустить анализ работы
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>Отчет о проверке</returns>
    [HttpPost("analyze/{workId}")]
    [ProducesResponseType(typeof(ReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnalyzeWork(Guid workId)
    {
        try
        {
            // Получаем информацию о работе из File Storing Service
            var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
            var httpClient = _httpClientFactory.CreateClient();
            
            var workResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/{workId}");
            if (!workResponse.IsSuccessStatusCode)
            {
                return NotFound($"Work with id {workId} not found");
            }

            var workJson = await workResponse.Content.ReadAsStringAsync();
            var work = System.Text.Json.JsonSerializer.Deserialize<WorkInfo>(workJson, 
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (work == null)
            {
                return NotFound();
            }

            // Получаем файл работы
            var fileResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/{workId}/download");
            if (!fileResponse.IsSuccessStatusCode)
            {
                return NotFound("File not found");
            }

            var tempPath = Path.Combine(Path.GetTempPath(), $"{workId}_{work.FileName}");
            var fileBytes = await fileResponse.Content.ReadAsByteArrayAsync();
            await System.IO.File.WriteAllBytesAsync(tempPath, fileBytes);

            var report = await _analysisService.AnalyzeWorkAsync(workId, tempPath, work.AssignmentId);

            // Сохраняем отчет в БД
            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            try
            {
                System.IO.File.Delete(tempPath);
            }
            catch { }

            var response = new ReportResponse
            {
                Id = report.Id,
                WorkId = report.WorkId,
                CreatedAt = report.CreatedAt,
                Status = report.Status.ToString(),
                IsPlagiarized = report.IsPlagiarized,
                SimilarityScore = report.SimilarityScore,
                Similarities = report.Similarities?.Select(s => new SimilarityMatchResponse
                {
                    WorkId = s.WorkId,
                    StudentName = s.StudentName,
                    SubmittedAt = s.SubmittedAt,
                    SimilarityPercentage = s.SimilarityPercentage
                }).ToList()
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing work {WorkId}", workId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Получить отчет по работе
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>Список отчетов по работе</returns>
    [HttpGet("work/{workId}")]
    [ProducesResponseType(typeof(List<ReportResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReportsByWork(Guid workId)
    {
        var reports = await _context.Reports
            .Where(r => r.WorkId == workId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var response = reports.Select(r => {
            List<SimilarityMatch>? similarities = null;
            if (!string.IsNullOrEmpty(r.ReportFilePath) && System.IO.File.Exists(r.ReportFilePath))
            {
                try
                {
                    var reportJson = System.IO.File.ReadAllText(r.ReportFilePath);
                    var fullReport = System.Text.Json.JsonSerializer.Deserialize<Report>(reportJson,
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    similarities = fullReport?.Similarities;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load similarities from report file {FilePath}", r.ReportFilePath);
                }
            }
            
            return new ReportResponse
            {
                Id = r.Id,
                WorkId = r.WorkId,
                CreatedAt = r.CreatedAt,
                Status = r.Status.ToString(),
                IsPlagiarized = r.IsPlagiarized,
                SimilarityScore = r.SimilarityScore,
                Similarities = similarities?.Select(s => new SimilarityMatchResponse
                {
                    WorkId = s.WorkId,
                    StudentName = s.StudentName,
                    SubmittedAt = s.SubmittedAt,
                    SimilarityPercentage = s.SimilarityPercentage
                }).ToList()
            };
        }).ToList();

        return Ok(response);
    }

    /// <summary>
    /// Получить все отчеты по заданию
    /// </summary>
    /// <param name="assignmentId">Идентификатор задания</param>
    /// <returns>Отчеты по всем работам задания</returns>
    [HttpGet("assignment/{assignmentId}")]
    [ProducesResponseType(typeof(WorksReportsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReportsByAssignment(string assignmentId)
    {
        var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
        var httpClient = _httpClientFactory.CreateClient();
        
        var worksResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/assignment/{assignmentId}");
        if (!worksResponse.IsSuccessStatusCode)
        {
            return Ok(new WorksReportsResponse { WorkId = Guid.Empty });
        }

        var worksJson = await worksResponse.Content.ReadAsStringAsync();
        var works = System.Text.Json.JsonSerializer.Deserialize<List<WorkInfo>>(worksJson,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (works == null || !works.Any())
        {
            return Ok(new WorksReportsResponse { WorkId = Guid.Empty });
        }

        var workIds = works.Select(w => w.Id).ToList();
        var reports = await _context.Reports
            .Where(r => workIds.Contains(r.WorkId))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var reportResponses = reports.Select(r => {
            List<SimilarityMatch>? similarities = null;
            if (!string.IsNullOrEmpty(r.ReportFilePath) && System.IO.File.Exists(r.ReportFilePath))
            {
                try
                {
                    var reportJson = System.IO.File.ReadAllText(r.ReportFilePath);
                    var fullReport = System.Text.Json.JsonSerializer.Deserialize<Report>(reportJson,
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    similarities = fullReport?.Similarities;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load similarities from report file {FilePath}", r.ReportFilePath);
                }
            }
            
            return new ReportResponse
            {
                Id = r.Id,
                WorkId = r.WorkId,
                CreatedAt = r.CreatedAt,
                Status = r.Status.ToString(),
                IsPlagiarized = r.IsPlagiarized,
                SimilarityScore = r.SimilarityScore,
                Similarities = similarities?.Select(s => new SimilarityMatchResponse
                {
                    WorkId = s.WorkId,
                    StudentName = s.StudentName,
                    SubmittedAt = s.SubmittedAt,
                    SimilarityPercentage = s.SimilarityPercentage
                }).ToList()
            };
        }).ToList();

        var response = new WorksReportsResponse
        {
            Reports = reportResponses
        };

        return Ok(response);
    }

    private class WorkInfo
    {
        public Guid Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string AssignmentId { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
    }
}
