namespace EquipmentScanner.Domain.Models;


public class User
{
    public User()
    {
    }
    
    public Guid Id { get; set; }
    
    public string Email { get; set; } = string.Empty;
    
    public string PasswordHash { get; set; } = string.Empty;
    
    public DateTime CreatedTime { get; set; }
    
    public bool IsAdmin { get; set; }
}
