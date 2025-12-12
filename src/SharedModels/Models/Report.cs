using System.ComponentModel.DataAnnotations.Schema;

namespace SharedModels.Models;

/// <summary>
/// Модель отчета о проверке работы на плагиат
/// </summary>
public class Report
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
    /// Статус отчета
    /// </summary>
    public ReportStatus Status { get; set; }

    /// <summary>
    /// Флаг наличия плагиата
    /// </summary>
    public bool IsPlagiarized { get; set; }

    /// <summary>
    /// Процент схожести с другими работами (0-100)
    /// </summary>
    public double SimilarityScore { get; set; }

    /// <summary>
    /// Путь к JSON файлу с полным отчетом
    /// </summary>
    public string? ReportFilePath { get; set; }
    
    /// <summary>
    /// Список совпадений с другими работами (не сохраняется в БД)
    /// </summary>
    [NotMapped]
    public List<SimilarityMatch>? Similarities { get; set; }
}

/// <summary>
/// Статус отчета о проверке
/// </summary>
public enum ReportStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}

/// <summary>
/// Информация о совпадении с другой работой
/// </summary>
public class SimilarityMatch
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
