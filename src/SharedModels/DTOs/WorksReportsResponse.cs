namespace SharedModels.DTOs;

/// <summary>
/// DTO для ответа со списком отчетов по работам
/// </summary>
public class WorksReportsResponse
{
    /// <summary>
    /// Идентификатор работы (используется при запросе по одной работе)
    /// </summary>
    public Guid WorkId { get; set; }

    /// <summary>
    /// Список отчетов
    /// </summary>
    public List<ReportResponse> Reports { get; set; } = new();
}
