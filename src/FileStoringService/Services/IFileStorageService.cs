namespace FileStoringService.Services;

/// <summary>
/// Интерфейс сервиса для хранения файлов
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Сохранить файл на диск
    /// </summary>
    /// <param name="file">Загружаемый файл</param>
    /// <param name="workId">Идентификатор работы</param>
    /// <returns>Путь к сохраненному файлу</returns>
    Task<string> SaveFileAsync(IFormFile file, Guid workId);

    /// <summary>
    /// Получить файл по пути
    /// </summary>
    /// <param name="filePath">Путь к файлу</param>
    /// <returns>Байты файла</returns>
    Task<byte[]> GetFileAsync(string filePath);
}
