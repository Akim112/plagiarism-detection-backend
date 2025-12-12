using Microsoft.AspNetCore.Http;

namespace SharedModels.DTOs;

/// <summary>
/// DTO для отправки работы на проверку
/// </summary>
public class SubmitWorkRequest
{
    /// <summary>
    /// Имя студента
    /// </summary>
    public string StudentName { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор задания
    /// </summary>
    public string AssignmentId { get; set; } = string.Empty;

    /// <summary>
    /// Файл работы
    /// </summary>
    public IFormFile File { get; set; } = null!;
}
