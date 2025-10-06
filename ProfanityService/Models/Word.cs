namespace ProfanityService.Models;
public class Word
{
    public int Id { get; set; }
    public string WordText { get; set; } = default!;
    public byte Severity { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}