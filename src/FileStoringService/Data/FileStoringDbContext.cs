using Microsoft.EntityFrameworkCore;
using SharedModels.Models;

namespace FileStoringService.Data;

/// <summary>
/// Контекст базы данных для хранения информации о работах
/// </summary>
public class FileStoringDbContext : DbContext
{
    public FileStoringDbContext(DbContextOptions<FileStoringDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Набор данных работ
    /// </summary>
    public DbSet<Work> Works { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Work>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StudentName).IsRequired();
            entity.Property(e => e.AssignmentId).IsRequired();
            entity.Property(e => e.FileName).IsRequired();
            entity.Property(e => e.FilePath).IsRequired();
        });
    }
}
