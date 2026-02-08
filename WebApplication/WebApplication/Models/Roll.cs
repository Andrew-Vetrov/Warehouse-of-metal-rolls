namespace WebApplication.Models;

public class Roll
{
    public int Id { get; set; }
    public decimal Length { get; set; }
    public decimal Weight { get; set; }
    public DateTime AddedDate { get; set; }
    public DateTime? RemovedDate { get; set; }
}

public record RollRequest(decimal Length, decimal Weight);