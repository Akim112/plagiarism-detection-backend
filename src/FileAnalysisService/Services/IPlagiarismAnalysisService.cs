namespace FileAnalysisService.Services;

/// <summary>
/// Интерфейс сервиса для анализа работ на плагиат
/// </summary>
public interface IPlagiarismAnalysisService
{
    /// <summary>
    /// Проанализировать работу на плагиат
    /// </summary>
    /// <param name="workId">Идентификатор работы</param>
    /// <param name="filePath">Путь к файлу работы</param>
    /// <param name="assignmentId">Идентификатор задания</param>
    /// <returns>Отчет о проверке</returns>
    Task<SharedModels.Models.Report> AnalyzeWorkAsync(Guid workId, string filePath, string assignmentId);
}
