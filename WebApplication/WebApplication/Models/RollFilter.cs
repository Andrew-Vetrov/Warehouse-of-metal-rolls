namespace WebApplication.Models;

public class RollFilter
{
    public int? MinId { get; set; }
    public int? MaxId { get; set; }
    
    public decimal? MinLength { get; set; }
    public decimal? MaxLength { get; set; }
    
    public decimal? MinWeight { get; set; }
    public decimal? MaxWeight { get; set; }
    
    public DateTime? MinAddedDate { get; set; }
    public DateTime? MaxAddedDate { get; set; }
    
    public DateTime? MinRemovedDate { get; set; }
    public DateTime? MaxRemovedDate { get; set; }
}