using Microsoft.AspNetCore.Mvc;
using SharedModels.DTOs;
using System.Text.Json;

namespace ApiGateway.Controllers;

/// <summary>
/// Контроллер для работы с работами студентов через API Gateway
/// </summary>
[ApiController]
[Route("api/works")]
public class WorksController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WorksController> _logger;

    public WorksController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<WorksController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Отправить работу на проверку
    /// </summary>
    /// <param name="request">Данные работы (имя студента, ID задания, файл)</param>
    /// <returns>Информация о загруженной работе</returns>
    [HttpPost]
    [ProducesResponseType(typeof(WorkResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SubmitWork([FromForm] SubmitWorkRequest request)
    {
        try
        {
            var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
            var httpClient = _httpClientFactory.CreateClient();

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(request.StudentName), "StudentName");
            content.Add(new StringContent(request.AssignmentId), "AssignmentId");
            content.Add(new StreamContent(request.File.OpenReadStream()), "File", request.File.FileName);

            var response = await httpClient.PostAsync($"{fileStoringServiceUrl}/api/Files/upload", content);
            
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable ||
                    response.StatusCode == System.Net.HttpStatusCode.BadGateway ||
                    response.StatusCode == System.Net.HttpStatusCode.GatewayTimeout)
                {
                    return StatusCode(503, "File Storing Service is unavailable");
                }
                return BadRequest(await response.Content.ReadAsStringAsync());
            }

            var workJson = await response.Content.ReadAsStringAsync();
            var work = JsonSerializer.Deserialize<WorkResponse>(workJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (work == null)
            {
                return StatusCode(500, "Failed to parse response");
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    var analysisServiceUrl = _configuration["Services:FileAnalysisService"] ?? "http://localhost:5002";
                    var analysisClient = _httpClientFactory.CreateClient();
                    await analysisClient.PostAsync($"{analysisServiceUrl}/api/Analysis/analyze/{work.Id}", null);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to trigger analysis for work {WorkId}", work.Id);
                }
            });

            return CreatedAtAction(nameof(GetWork), new { id = work.Id }, work);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to File Storing Service");
            return StatusCode(503, "File Storing Service is unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting work");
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
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetWork(Guid id)
    {
        try
        {
            var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
            var httpClient = _httpClientFactory.CreateClient();

            var response = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/{id}");
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(503, "File Storing Service is unavailable");
            }

            var workJson = await response.Content.ReadAsStringAsync();
            var work = JsonSerializer.Deserialize<WorkResponse>(workJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return Ok(work);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to File Storing Service");
            return StatusCode(503, "File Storing Service is unavailable");
        }
    }

    /// <summary>
    /// Получить отчеты по работе
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>Список отчетов о проверке работы</returns>
    [HttpGet("{workId}/reports")]
    [ProducesResponseType(typeof(WorksReportsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetWorkReports(Guid workId)
    {
        try
        {
            var analysisServiceUrl = _configuration["Services:FileAnalysisService"] ?? "http://localhost:5002";
            var httpClient = _httpClientFactory.CreateClient();

            var response = await httpClient.GetAsync($"{analysisServiceUrl}/api/Analysis/work/{workId}");
            
            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(503, "File Analysis Service is unavailable");
            }

            var reportsJson = await response.Content.ReadAsStringAsync();
            var reports = JsonSerializer.Deserialize<List<ReportResponse>>(reportsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var result = new WorksReportsResponse
            {
                WorkId = workId,
                Reports = reports ?? new List<ReportResponse>()
            };

            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to File Analysis Service");
            return StatusCode(503, "File Analysis Service is unavailable");
        }
    }

    /// <summary>
    /// Получить отчеты по заданию
    /// </summary>
    /// <param name="assignmentId">Идентификатор задания</param>
    /// <returns>Отчеты по всем работам задания</returns>
    [HttpGet("assignment/{assignmentId}/reports")]
    [ProducesResponseType(typeof(WorksReportsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetAssignmentReports(string assignmentId)
    {
        try
        {
            var analysisServiceUrl = _configuration["Services:FileAnalysisService"] ?? "http://localhost:5002";
            var httpClient = _httpClientFactory.CreateClient();

            var response = await httpClient.GetAsync($"{analysisServiceUrl}/api/Analysis/assignment/{assignmentId}");
            
            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(503, "File Analysis Service is unavailable");
            }

            var reportsJson = await response.Content.ReadAsStringAsync();
            var reports = JsonSerializer.Deserialize<WorksReportsResponse>(reportsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return Ok(reports ?? new WorksReportsResponse());
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to File Analysis Service");
            return StatusCode(503, "File Analysis Service is unavailable");
        }
    }

    /// <summary>
    /// Получить облако слов для работы
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>PNG изображение облака слов</returns>
    [HttpGet("{workId}/wordcloud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetWordCloud(Guid workId)
    {
        try
        {
            var analysisServiceUrl = _configuration["Services:FileAnalysisService"] ?? "http://localhost:5002";
            var httpClient = _httpClientFactory.CreateClient();

            var response = await httpClient.GetAsync($"{analysisServiceUrl}/api/WordCloud/work/{workId}");
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(503, "File Analysis Service is unavailable");
            }

            var imageBytes = await response.Content.ReadAsByteArrayAsync();
            return File(imageBytes, "image/png");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to File Analysis Service");
            return StatusCode(503, "File Analysis Service is unavailable");
        }
    }
}
