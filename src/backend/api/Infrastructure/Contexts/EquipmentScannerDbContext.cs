using EquipmentScanner.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Contexts;

public class EquipmentScannerDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    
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
