using EquipmentScanner.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Contexts;

public class EquipmentScannerDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<ScanRequest> ScanRequests { get; set; }
    
    public EquipmentScannerDbContext(DbContextOptions<EquipmentScannerDbContext> options) :
        base(options)
    {}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        SetupIdentityModel(modelBuilder);
    }
    
    public static void SetupIdentityModel(ModelBuilder modelBuilder)
    {
        SetupUser(modelBuilder);
        SetupScanRequest(modelBuilder);
    }
    
    private static void SetupScanRequest(ModelBuilder modelBuilder)
    {
        var scanEntity = modelBuilder.Entity<ScanRequest>();

        scanEntity.ToTable("ScanRequests", s => s.HasComment("Фотографии для сканирования"));
        scanEntity.HasIndex(s => s.StoredFileName).IsUnique();
        scanEntity.HasIndex(s => new { s.Status, s.CreatedTime });
        scanEntity.HasOne<User>().WithMany().HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        scanEntity.Property(s => s.Id).HasComment("Id").IsRequired();
        scanEntity.Property(s => s.UserId).HasComment("Пользователь, загрузивший фотографию").IsRequired();
        scanEntity.Property(s => s.OriginalFileName).HasMaxLength(255).HasComment("Исходное имя фотографии").IsRequired();
        scanEntity.Property(s => s.StoredFileName).HasMaxLength(40).HasComment("Имя файла в хранилище").IsRequired();
        scanEntity.Property(s => s.ContentType).HasMaxLength(100).HasComment("Формат фотографии").IsRequired();
        scanEntity.Property(s => s.Size).HasComment("Размер файла в байтах").IsRequired();
        scanEntity.Property(s => s.CreatedTime).HasComment("Время загрузки").IsRequired();
        scanEntity.Property(s => s.Status).HasComment("Статус сканирования").IsRequired();
        scanEntity.Property(s => s.CodesJson).HasDefaultValue("[]").HasComment("Распознанные коды в JSON").IsRequired();
        scanEntity.Property(s => s.Error).HasMaxLength(500).HasComment("Ошибка распознавания");
        scanEntity.Property(s => s.CompletedTime).HasComment("Время завершения распознавания");
    }

    private static void SetupUser(ModelBuilder modelBuilder)
    {
        var userEntity = modelBuilder.Entity<User>();

        userEntity.ToTable("Users", u => u.HasComment("Пользователи"));

        userEntity.HasIndex(u => u.Email).IsUnique();

        userEntity.Property(u => u.Id).HasComment("Id").IsRequired();
        userEntity.Property(u => u.Email).HasComment("email").IsRequired();
        userEntity.Property(u => u.PasswordHash).HasComment("хэшированный пароль").IsRequired();
        userEntity.Property(u => u.CreatedTime).HasComment("время создания").IsRequired();
        userEntity.Property(u => u.IsAdmin).HasComment("является ли пользователь админом").IsRequired();
    }
}
