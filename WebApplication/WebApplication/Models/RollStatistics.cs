namespace WebApplication.Models;

public class RollStatistics
{
    public int AddedCount { get; set; }
    public int RemovedCount { get; set; }
    public decimal AverageLength { get; set; }
    public decimal AverageWeight { get; set; }
    public decimal MaxLength { get; set; }
    public decimal MinLength { get; set; }
    public decimal MaxWeight { get; set; }
    public decimal MinWeight { get; set; }
    public decimal TotalWeight { get; set; }
    public TimeSpan? MaxDuration { get; set; }
    public TimeSpan? MinDuration { get; set; }
}