using EquipmentScanner.Domain.Models;
using Microsoft.EntityFrameworkCore;
using EquipmentScanner.Infrastructure.SeedData;

namespace EquipmentScanner.Infrastructure.Contexts;

public class EquipmentScannerDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<ScanRequest> ScanRequests { get; set; }
    public DbSet<EquipmentType> EquipmentTypes { get; set; }
    public DbSet<ProductionObject> ProductionObjects { get; set; }
    public DbSet<Equipment> Equipment { get; set; }
    public DbSet<ScanCode> ScanCodes { get; set; }
    
    public EquipmentScannerDbContext(DbContextOptions<EquipmentScannerDbContext> options) :
        base(options)
    {}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        SetupUser(modelBuilder);
        SetupScanRequest(modelBuilder);
        SetupEquipmentType(modelBuilder);
        SetupProductionObject(modelBuilder);
        SetupEquipment(modelBuilder);
        SetupScanCode(modelBuilder);
        OilfieldDemoData.Seed(modelBuilder);
    }
    
    private static void SetupEquipmentType(ModelBuilder modelBuilder)
    {
        var typeEntity = modelBuilder.Entity<EquipmentType>();
        typeEntity.ToTable("EquipmentTypes", t => t.HasComment("Типы оборудования"));
        typeEntity.HasIndex(t => t.Code).IsUnique();
        typeEntity.Property(t => t.Id).HasComment("Id").IsRequired();
        typeEntity.Property(t => t.Code).HasMaxLength(32).HasComment("Код типа").IsRequired();
        typeEntity.Property(t => t.Name).HasMaxLength(100).HasComment("Название типа").IsRequired();
    }

    private static void SetupProductionObject(ModelBuilder modelBuilder)
    {
        var objectEntity = modelBuilder.Entity<ProductionObject>();
        objectEntity.ToTable("ProductionObjects", o => o.HasComment("Объекты добычи нефти"));
        objectEntity.HasIndex(o => o.Code).IsUnique();
        objectEntity.Property(o => o.Id).HasComment("Id").IsRequired();
        objectEntity.Property(o => o.Code).HasMaxLength(50).HasComment("Код объекта").IsRequired();
        objectEntity.Property(o => o.Name).HasMaxLength(150).HasComment("Название объекта").IsRequired();
        objectEntity.Property(o => o.Type).HasMaxLength(100).HasComment("Тип объекта").IsRequired();
        objectEntity.Property(o => o.Location).HasMaxLength(250).HasComment("Местоположение").IsRequired();
        objectEntity.Property(o => o.Description).HasMaxLength(1000).HasComment("Описание");
    }

    private static void SetupEquipment(ModelBuilder modelBuilder)
    {
        var equipmentEntity = modelBuilder.Entity<Equipment>();
        equipmentEntity.ToTable("Equipment", e =>
        {
            e.HasComment("Оборудование объектов добычи нефти");
            e.HasCheckConstraint("CK_Equipment_Parameters_Object", "jsonb_typeof(\"Parameters\") = 'object'");
        });
        equipmentEntity.HasIndex(e => e.Code).IsUnique();
        equipmentEntity.HasOne(e => e.EquipmentType).WithMany(t => t.Equipment)
            .HasForeignKey(e => e.EquipmentTypeId).OnDelete(DeleteBehavior.Restrict);
        equipmentEntity.HasOne(e => e.ProductionObject).WithMany(o => o.Equipment)
            .HasForeignKey(e => e.ProductionObjectId).OnDelete(DeleteBehavior.Restrict);
        equipmentEntity.Property(e => e.Id).HasComment("Id").IsRequired();
        equipmentEntity.Property(e => e.Code).HasMaxLength(50).HasComment("Код на маркировке оборудования").IsRequired();
        equipmentEntity.Property(e => e.Name).HasMaxLength(150).HasComment("Название оборудования").IsRequired();
        equipmentEntity.Property(e => e.EquipmentTypeId).HasComment("Тип оборудования").IsRequired();
        equipmentEntity.Property(e => e.ProductionObjectId).HasComment("Объект добычи нефти").IsRequired();
        equipmentEntity.Property(e => e.Manufacturer).HasMaxLength(100).HasComment("Изготовитель");
        equipmentEntity.Property(e => e.Model).HasMaxLength(100).HasComment("Модель");
        equipmentEntity.Property(e => e.SerialNumber).HasMaxLength(100).HasComment("Заводской номер");
        equipmentEntity.Property(e => e.Location).HasMaxLength(250).HasComment("Место установки на объекте");
        equipmentEntity.Property(e => e.Description).HasMaxLength(1000).HasComment("Описание");
        equipmentEntity.Property(e => e.Parameters).HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb")
            .HasComment("Технические характеристики в JSON").IsRequired();
    }

    private static void SetupScanCode(ModelBuilder modelBuilder)
    {
        var codeEntity = modelBuilder.Entity<ScanCode>();
        codeEntity.ToTable("ScanCodes", c =>
        {
            c.HasComment("Распознанные коды оборудования");
            c.HasCheckConstraint("CK_ScanCodes_Position", "\"Position\" >= 0");
        });
        codeEntity.HasIndex(c => new { c.ScanRequestId, c.Position }).IsUnique();
        codeEntity.HasOne(c => c.ScanRequest).WithMany(s => s.Codes)
            .HasForeignKey(c => c.ScanRequestId).OnDelete(DeleteBehavior.Cascade);
        codeEntity.HasOne(c => c.Equipment).WithMany()
            .HasForeignKey(c => c.EquipmentId).OnDelete(DeleteBehavior.SetNull);
        codeEntity.Property(c => c.Id).HasComment("Id").IsRequired();
        codeEntity.Property(c => c.ScanRequestId).HasComment("Задача сканирования").IsRequired();
        codeEntity.Property(c => c.Position).HasComment("Порядок кода в результате").IsRequired();
        codeEntity.Property(c => c.Text).HasMaxLength(8192).HasComment("Текст распознанного кода").IsRequired();
        codeEntity.Property(c => c.Format).HasMaxLength(64).HasComment("Формат кода").IsRequired();
        codeEntity.Property(c => c.EquipmentId).HasComment("Оборудование, если код найден в каталоге");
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
        scanEntity.Property(s => s.Name).HasMaxLength(255).HasComment("Название задачи сканирования").IsRequired();
        scanEntity.Property(s => s.UserId).HasComment("Пользователь, загрузивший фотографию").IsRequired();
        scanEntity.Property(s => s.OriginalFileName).HasMaxLength(255).HasComment("Исходное имя фотографии").IsRequired();
        scanEntity.Property(s => s.StoredFileName).HasMaxLength(40).HasComment("Имя файла в хранилище").IsRequired();
        scanEntity.Property(s => s.ContentType).HasMaxLength(100).HasComment("Формат фотографии").IsRequired();
        scanEntity.Property(s => s.Size).HasComment("Размер файла в байтах").IsRequired();
        scanEntity.Property(s => s.CreatedTime).HasComment("Время загрузки").IsRequired();
        scanEntity.Property(s => s.Status).HasComment("Статус сканирования").IsRequired();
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
