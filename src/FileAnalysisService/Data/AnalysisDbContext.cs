using Microsoft.EntityFrameworkCore;
using SharedModels.Models;

namespace FileAnalysisService.Data;

/// <summary>
/// Контекст базы данных для хранения отчетов о проверке
/// </summary>
public class AnalysisDbContext : DbContext
{
    public AnalysisDbContext(DbContextOptions<AnalysisDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Набор данных отчетов
    /// </summary>
    public DbSet<Report> Reports { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.WorkId).IsRequired();
            entity.Property(e => e.Status).IsRequired();
        });

        modelBuilder.Entity<SimilarityMatch>(entity =>
        {
            entity.HasNoKey();
        });
    }
}
