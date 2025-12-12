using System.Text;
using System.Text.Json;
using SharedModels.Models;

namespace FileAnalysisService.Services;

/// <summary>
/// Сервис для анализа работ на плагиат
/// </summary>
public class PlagiarismAnalysisService : IPlagiarismAnalysisService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PlagiarismAnalysisService> _logger;

    public PlagiarismAnalysisService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<PlagiarismAnalysisService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Report> AnalyzeWorkAsync(Guid workId, string filePath, string assignmentId)
    {
        var report = new Report
        {
            Id = Guid.NewGuid(),
            WorkId = workId,
            CreatedAt = DateTime.UtcNow,
            Status = ReportStatus.Processing
        };

        try
        {
            var currentWorkContent = await ReadFileContentAsync(filePath);
            if (string.IsNullOrWhiteSpace(currentWorkContent))
            {
                _logger.LogWarning("Current work content is empty for work {WorkId}", workId);
                report.Status = ReportStatus.Failed;
                return report;
            }
            
            _logger.LogInformation("Current work content length: {Length} chars", currentWorkContent.Length);

            // Получаем список всех работ по этому заданию из File Storing Service
            var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
            var httpClient = _httpClientFactory.CreateClient();
            
            var worksResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/assignment/{assignmentId}");
            if (!worksResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to get works for assignment {AssignmentId}", assignmentId);
                report.Status = ReportStatus.Failed;
                return report;
            }

            var worksJson = await worksResponse.Content.ReadAsStringAsync();
            var works = JsonSerializer.Deserialize<List<WorkInfo>>(worksJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (works == null || works.Count <= 1)
            {
                report.Status = ReportStatus.Completed;
                report.IsPlagiarized = false;
                report.SimilarityScore = 0;
                return report;
            }

            var currentWork = works.FirstOrDefault(w => w.Id == workId);
            if (currentWork == null)
            {
                _logger.LogWarning("Current work {WorkId} not found in works list", workId);
                report.Status = ReportStatus.Failed;
                return report;
            }

            var similarities = new List<SimilarityMatch>();
            double maxSimilarity = 0;
            bool isPlagiarized = false;

            foreach (var otherWork in works.Where(w => w.Id != workId))
            {
                try
                {
                    var fileResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/{otherWork.Id}/download");
                    if (!fileResponse.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    var otherWorkBytes = await fileResponse.Content.ReadAsByteArrayAsync();
                    var otherWorkContent = DecodeText(otherWorkBytes);
                    
                    _logger.LogInformation("Comparing work {WorkId} with {OtherWorkId}. Other work content length: {Length}", 
                        workId, otherWork.Id, otherWorkContent.Length);

                    // Вычисляем схожесть
                    var similarity = CalculateSimilarity(currentWorkContent, otherWorkContent);
                    
                    _logger.LogInformation("Similarity between {WorkId} and {OtherWorkId}: {Similarity}%", 
                        workId, otherWork.Id, similarity * 100);
                    
                    if (similarity > maxSimilarity)
                    {
                        maxSimilarity = similarity;
                    }

                    if (similarity > 0.5) // Порог 50% для учета как совпадения
                    {
                        similarities.Add(new SimilarityMatch
                        {
                            WorkId = otherWork.Id,
                            StudentName = otherWork.StudentName,
                            SubmittedAt = otherWork.SubmittedAt,
                            SimilarityPercentage = similarity * 100
                        });
                    }

                    if (similarity > 0.8 && otherWork.SubmittedAt < currentWork.SubmittedAt)
                    {
                        isPlagiarized = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error comparing with work {WorkId}", otherWork.Id);
                }
            }

            report.SimilarityScore = maxSimilarity * 100;
            report.IsPlagiarized = isPlagiarized;
            report.Similarities = similarities;
            report.Status = ReportStatus.Completed;

            var reportsPath = _configuration["Reports:Path"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Reports");
            if (!Directory.Exists(reportsPath))
            {
                Directory.CreateDirectory(reportsPath);
            }

            var reportFilePath = Path.Combine(reportsPath, $"{report.Id}.json");
            var reportJson = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            await System.IO.File.WriteAllTextAsync(reportFilePath, reportJson);
            report.ReportFilePath = reportFilePath;

            _logger.LogInformation("Analysis completed for work {WorkId}. Similarity: {Similarity}%, Plagiarized: {IsPlagiarized}",
                workId, report.SimilarityScore, report.IsPlagiarized);

            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing work {WorkId}", workId);
            report.Status = ReportStatus.Failed;
            return report;
        }
    }

    private async Task<string> ReadFileContentAsync(string filePath)
    {
        try
        {
            var bytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return DecodeText(bytes);
        }
        catch
        {
            return string.Empty;
        }
    }

    private string DecodeText(byte[] bytes)
    {
        try
        {
            Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            
            string text = Encoding.UTF8.GetString(bytes);
            
            var cyrillicRange = text.Count(c => c >= 0x0400 && c <= 0x04FF);
            var asciiLetters = text.Count(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'));
            var nonAsciiNonCyrillic = text.Count(c => c > 127 && (c < 0x0400 || c > 0x04FF));
            
            if (nonAsciiNonCyrillic > text.Length * 0.3 && cyrillicRange == 0 && text.Length > 0)
            {
                try
                {
                    var encoding = Encoding.GetEncoding("windows-1251");
                    text = encoding.GetString(bytes);
                    _logger.LogInformation("Used Windows-1251 encoding for file content");
                }
                catch
                {
                }
            }
            
            return text;
        }
        catch
        {
            try
            {
                Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                var encoding = Encoding.GetEncoding("windows-1251");
                return encoding.GetString(bytes);
            }
            catch
            {
                return Encoding.UTF8.GetString(bytes);
            }
        }
    }

    private double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2))
        {
            _logger.LogWarning("One of the texts is empty");
            return 0;
        }

        var normalized1 = NormalizeText(text1);
        var normalized2 = NormalizeText(text2);
        
        if (string.IsNullOrWhiteSpace(normalized1) || string.IsNullOrWhiteSpace(normalized2))
        {
            _logger.LogWarning("Normalized text is empty");
            return 0;
        }

        var words1 = normalized1.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var words2 = normalized2.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        if (words1.Length == 0 || words2.Length == 0)
        {
            _logger.LogWarning("No words found after normalization. Words1: {Count1}, Words2: {Count2}", words1.Length, words2.Length);
            return 0;
        }

        var set1 = new HashSet<string>(words1, StringComparer.OrdinalIgnoreCase);
        var set2 = new HashSet<string>(words2, StringComparer.OrdinalIgnoreCase);

        var intersection = set1.Intersect(set2).Count();
        var union = set1.Union(set2).Count();

        if (union == 0)
        {
            _logger.LogWarning("Union is zero - no common words");
            return 0;
        }

        var similarity = (double)intersection / union;
        _logger.LogInformation("Similarity calculation: intersection={Intersection}, union={Union}, similarity={Similarity}%", 
            intersection, union, similarity * 100);
        
        return similarity;
    }

    private string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var normalized = new StringBuilder();
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
            {
                normalized.Append(char.ToLowerInvariant(c));
            }
        }
        
        var result = normalized.ToString();
        _logger.LogInformation("Normalized text: length={Length}, preview={Preview}", 
            result.Length, result.Substring(0, Math.Min(50, result.Length)));
        
        return result;
    }

    private class WorkInfo
    {
        public Guid Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
    }
}
