namespace SharedModels.DTOs;

/// <summary>
/// DTO для ответа с отчетом о проверке
/// </summary>
public class ReportResponse
{
    /// <summary>
    /// Уникальный идентификатор отчета
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор проверяемой работы
    /// </summary>
    public Guid WorkId { get; set; }

    /// <summary>
    /// Дата и время создания отчета
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Статус отчета (Pending, Processing, Completed, Failed)
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Флаг наличия плагиата
    /// </summary>
    public bool IsPlagiarized { get; set; }

    /// <summary>
    /// Процент схожести с другими работами (0-100)
    /// </summary>
    public double SimilarityScore { get; set; }

    /// <summary>
    /// Список совпадений с другими работами
    /// </summary>
    public List<SimilarityMatchResponse>? Similarities { get; set; }
}

/// <summary>
/// DTO для информации о совпадении с другой работой
/// </summary>
public class SimilarityMatchResponse
{
    /// <summary>
    /// Идентификатор работы с совпадением
    /// </summary>
    public Guid WorkId { get; set; }

    /// <summary>
    /// Имя студента, сдавшего работу с совпадением
    /// </summary>
    public string StudentName { get; set; } = string.Empty;

    /// <summary>
    /// Дата и время отправки работы с совпадением
    /// </summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>
    /// Процент схожести (0-100)
    /// </summary>
    public double SimilarityPercentage { get; set; }
}
