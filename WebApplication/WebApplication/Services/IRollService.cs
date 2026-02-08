using WebApplication.Models;

namespace WebApplication.Services;

public interface IRollService
{
    Task<Roll> CreateRollAsync(decimal length, decimal weight);
    Task<Roll?> DeleteRollAsync(int id);
    Task<IEnumerable<Roll>> GetRollsAsync(RollFilter filter);
    Task<RollStatistics> GetStatisticsAsync(DateTime startDate, DateTime endDate);
}