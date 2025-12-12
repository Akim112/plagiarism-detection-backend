namespace SharedModels.DTOs;

/// <summary>
/// DTO для ответа с информацией о работе
/// </summary>
public class WorkResponse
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
}
