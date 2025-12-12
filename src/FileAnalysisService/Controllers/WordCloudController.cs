using FileAnalysisService.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace FileAnalysisService.Controllers;

/// <summary>
/// Контроллер для генерации облака слов
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class WordCloudController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WordCloudController> _logger;

    public WordCloudController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<WordCloudController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Получить облако слов для работы
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>PNG изображение облака слов</returns>
    [HttpGet("work/{workId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWordCloud(Guid workId)
    {
        try
        {
            var fileStoringServiceUrl = _configuration["Services:FileStoringService"] ?? "http://localhost:5001";
            var httpClient = _httpClientFactory.CreateClient();
            
            var fileResponse = await httpClient.GetAsync($"{fileStoringServiceUrl}/api/Files/{workId}/download");
            if (!fileResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning("Work file {WorkId} not found in File Storing Service. Status: {StatusCode}", workId, fileResponse.StatusCode);
                return NotFound("Work file not found");
            }

            var fileBytes = await fileResponse.Content.ReadAsByteArrayAsync();
            
            string text;
            try
            {
                Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                
                string text1251 = string.Empty;
                string textUtf8 = string.Empty;
                
                try
                {
                    var encoding1251 = Encoding.GetEncoding("windows-1251");
                    text1251 = encoding1251.GetString(fileBytes);
                }
                catch { }
                
                try
                {
                    textUtf8 = Encoding.UTF8.GetString(fileBytes);
                }
                catch { }
                
                var cyrillic1251 = text1251.Count(c => (c >= 0x0410 && c <= 0x044F) || c == 0x0401 || c == 0x0451);
                var cyrillicUtf8 = textUtf8.Count(c => (c >= 0x0410 && c <= 0x044F) || c == 0x0401 || c == 0x0451);
                
                var invalidChars1251 = text1251.Count(c => char.IsControl(c) && c != '\n' && c != '\r' && c != '\t');
                var invalidCharsUtf8 = textUtf8.Count(c => char.IsControl(c) && c != '\n' && c != '\r' && c != '\t');
                
                if (cyrillic1251 > cyrillicUtf8 || (invalidCharsUtf8 > invalidChars1251 && text1251.Length > 0))
                {
                    text = text1251;
                    _logger.LogInformation("Used Windows-1251 encoding (cyrillic: {Count})", cyrillic1251);
                }
                else
                {
                    text = textUtf8;
                    _logger.LogInformation("Used UTF-8 encoding (cyrillic: {Count})", cyrillicUtf8);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decoding file content");
                return StatusCode(500, "Failed to read file content");
            }

            text = System.Text.RegularExpressions.Regex.Replace(text, @"\b([а-яё]+)([А-ЯЁ])([а-яё]*)\b", m => 
                m.Groups[1].Value + char.ToLowerInvariant(m.Groups[2].Value[0]) + m.Groups[3].Value);
            
            _logger.LogInformation("Extracted text length: {Length}, first 100 chars: {Preview}", 
                text.Length, text.Substring(0, Math.Min(100, text.Length)));

            var words = ExtractWords(text);
            if (words.Count == 0)
            {
                return StatusCode(500, "No words found in the file");
            }

            var wordFrequencies = words
                .GroupBy(w => w.ToLowerInvariant())
                .Select(g => new { word = g.Key, count = g.Count() })
                .OrderByDescending(w => w.count)
                .Take(100)
                .ToDictionary(w => w.word, w => w.count);

            _logger.LogInformation("Found {Count} unique words", wordFrequencies.Count);

            var textForCloud = string.Join(" ", wordFrequencies.SelectMany(kvp => Enumerable.Repeat(kvp.Key, kvp.Value)));
            
            if (string.IsNullOrWhiteSpace(textForCloud))
            {
                _logger.LogWarning("No text available for word cloud after processing for work {WorkId}", workId);
                return StatusCode(500, "No text available for word cloud");
            }

            var quickChartUrl = $"https://quickchart.io/wordcloud?text={Uri.EscapeDataString(textForCloud)}&width=1000&height=600&format=png";
            _logger.LogInformation("Requesting wordcloud from QuickChart: {QuickChartUrl}", quickChartUrl);
            
            var chartResponse = await httpClient.GetAsync(quickChartUrl);
            if (!chartResponse.IsSuccessStatusCode)
            {
                _logger.LogError("QuickChart API returned status {StatusCode} for work {WorkId}. Response: {Response}", 
                    chartResponse.StatusCode, workId, await chartResponse.Content.ReadAsStringAsync());
                return StatusCode(500, $"Failed to generate word cloud. Status: {chartResponse.StatusCode}");
            }

            var imageBytes = await chartResponse.Content.ReadAsByteArrayAsync();
            return File(imageBytes, "image/png");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating word cloud for work {WorkId}", workId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Извлекает слова из текста с фильтрацией
    /// </summary>
    /// <param name="text">Исходный текст</param>
    /// <returns>Список слов после фильтрации</returns>
    private List<string> ExtractWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new List<string>();
        }

        var normalized = new StringBuilder();
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
            {
                normalized.Append(c);
            }
            else
            {
                normalized.Append(' ');
            }
        }

        var words = normalized.ToString()
            .Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => {
                // Фильтруем слова:
                // 1. Длина больше 2 символов
                // 2. Содержат хотя бы одну букву (не только цифры)
                // 3. НЕ начинаются с кавычек или апострофов
                if (w.Length <= 2) return false;
                if (!w.Any(char.IsLetter)) return false;
                
                var firstChar = w[0];
                var quoteChars = new[] { '\'', '"', '«', '»', '„', '‚', '`', '\u2019', '\u2018', '\u201C', '\u201D' };
                if (quoteChars.Contains(firstChar))
                {
                    return false;
                }
                
                return true;
            })
            .Select(w => {
                w = w.TrimEnd('\'', '"', '«', '»', '„', '‚', '`', '\u2019', '\u2018', '\u201C', '\u201D');
                return w.ToLowerInvariant();
            })
            .Where(w => w.Length > 2)
            .ToList();

        var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "a", "an", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by",
            "is", "are", "was", "were", "be", "been", "being", "have", "has", "had", "do", "does", "did",
            "this", "that", "these", "those", "it", "its", "they", "them", "their", "there", "then",
            "для", "это", "этот", "эта", "как", "так", "что", "или", "но", "а", "и", "в", "на", "с", "по", "от", "до", "из", "к", "о", "об", "про", "со", "у", "за", "над", "под", "при", "через", "я", "ты", "он", "она", "мы", "вы", "они"
        };

        var filtered = words
            .Where(w => !stopWords.Contains(w))
            .Where(w => w.Length >= 3)
            .ToList();
        
        _logger.LogInformation("Extracted {Count} words after filtering (from {Total} total)", filtered.Count, words.Count);
        
        return filtered;
    }
}
