namespace SharedModels.Models;

/// <summary>
/// Модель работы студента
/// </summary>
public class Work
{
    /// <summary>
    /// Уникальный идентификатор работы
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Имя студента
    /// </summary>
    public string StudentName { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор задания
    /// </summary>
    public string AssignmentId { get; set; } = string.Empty;

    /// <summary>
    /// Дата и время отправки работы
    /// </summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>
    /// Имя файла работы
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Путь к файлу на диске
    /// </summary>
    public string FilePath { get; set; } = string.Empty;
}
