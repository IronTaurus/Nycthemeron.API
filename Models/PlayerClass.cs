

public class PlayerClass
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = null!;
    public string? MainClass { get; set; }
    public string? SubClass { get; set; }
    public string? Description { get; set; }
    public List<Card> Cards { get; set; } = new();
}