using Npgsql;
using WebApplication.Models;

namespace WebApplication.Services;

public class RollService(IConfiguration configuration) : IRollService
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection") 
                                                ?? throw new InvalidOperationException("Connection string not found");

    public async Task<Roll> CreateRollAsync(decimal length, decimal weight)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        const string sql = """
                           INSERT INTO rolls (length, weight) 
                           VALUES (@length, @weight)
                           RETURNING id, length, weight, added_date, removed_date
                           """;
        
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@length", length);
        command.Parameters.AddWithValue("@weight", weight);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new Roll
        {
            Id = reader.GetInt32(0),
            Length = reader.GetDecimal(1),
            Weight = reader.GetDecimal(2),
            AddedDate = reader.GetDateTime(3),
            RemovedDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
        };
    }
    
    public async Task<Roll?> DeleteRollAsync(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        const string selectSql = "SELECT * FROM rolls WHERE id = @id AND removed_date IS NULL";
        await using var selectCmd = new NpgsqlCommand(selectSql, connection);
        selectCmd.Parameters.AddWithValue("@id", id);

        await using var reader = await selectCmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }
        
        var roll = new Roll
        {
            Id = reader.GetInt32(0),
            Length = reader.GetDecimal(1),
            Weight = reader.GetDecimal(2),
            AddedDate = reader.GetDateTime(3)
        };
        
        await reader.CloseAsync();

        const string updateSql = "UPDATE rolls SET removed_date = NOW() WHERE id = @id";
        await using var updateCmd = new NpgsqlCommand(updateSql, connection);
        updateCmd.Parameters.AddWithValue("@id", id);
        await updateCmd.ExecuteNonQueryAsync();
        
        roll.RemovedDate = DateTime.UtcNow;
        
        return roll;
    }
    
    public async Task<IEnumerable<Roll>> GetRollsAsync(RollFilter filter)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        var whereConditions = new List<string> { "removed_date IS NULL" };
        var parameters = new List<NpgsqlParameter>();

        if (filter.MinId.HasValue)
        {
            whereConditions.Add("id >= @minId");
            parameters.Add(new NpgsqlParameter("@minId", filter.MinId.Value));
        }
        if (filter.MaxId.HasValue)
        {
            whereConditions.Add("id <= @maxId");
            parameters.Add(new NpgsqlParameter("@maxId", filter.MaxId.Value));
        }

        if (filter.MinLength.HasValue)
        {
            whereConditions.Add("length >= @minLength");
            parameters.Add(new NpgsqlParameter("@minLength", filter.MinLength.Value));
        }
        if (filter.MaxLength.HasValue)
        {
            whereConditions.Add("length <= @maxLength");
            parameters.Add(new NpgsqlParameter("@maxLength", filter.MaxLength.Value));
        }

        if (filter.MinWeight.HasValue)
        {
            whereConditions.Add("weight >= @minWeight");
            parameters.Add(new NpgsqlParameter("@minWeight", filter.MinWeight.Value));
        }
        if (filter.MaxWeight.HasValue)
        {
            whereConditions.Add("weight <= @maxWeight");
            parameters.Add(new NpgsqlParameter("@maxWeight", filter.MaxWeight.Value));
        }

        if (filter.MinAddedDate.HasValue)
        {
            whereConditions.Add("added_date >= @minAddedDate");
            parameters.Add(new NpgsqlParameter("@minAddedDate", filter.MinAddedDate.Value));
        }
        if (filter.MaxAddedDate.HasValue)
        {
            whereConditions.Add("added_date <= @maxAddedDate");
            parameters.Add(new NpgsqlParameter("@maxAddedDate", filter.MaxAddedDate.Value));
        }

        var sql = $"SELECT id, length, weight, added_date, removed_date FROM rolls WHERE {string.Join(" AND ", whereConditions)} ORDER BY added_date DESC";

        await using var command = new NpgsqlCommand(sql, connection);
        
        foreach (var param in parameters)
        {
            command.Parameters.Add(param);
        }

        var rolls = new List<Roll>();
        await using var reader = await command.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            rolls.Add(new Roll
            {
                Id = reader.GetInt32(0),
                Length = reader.GetDecimal(1),
                Weight = reader.GetDecimal(2),
                AddedDate = reader.GetDateTime(3),
                RemovedDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
            });
        }

        return rolls;
    }
    
    public async Task<RollStatistics> GetStatisticsAsync(DateTime startDate, DateTime endDate)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        const string sql = """
                           WITH period_rolls AS (
                                SELECT 
                                    id,
                                    length,
                                    weight,
                                    added_date,
                                    removed_date,
                                    (added_date <= @endDate AND 
                                    (removed_date IS NULL OR removed_date >= @startDate)) as was_in_period
                                FROM rolls
                           ),
                           stats AS (
                                SELECT 
                                    COUNT(CASE WHEN was_in_period THEN 1 END) as total_count,
                                    COUNT(CASE WHEN added_date BETWEEN @startDate AND @endDate THEN 1 END) as added_count,
                                    COUNT(CASE WHEN removed_date BETWEEN @startDate AND @endDate THEN 1 END) as removed_count,
                                    AVG(CASE WHEN was_in_period THEN length END) as avg_length,
                                    AVG(CASE WHEN was_in_period THEN weight END) as avg_weight,
                                    MAX(CASE WHEN was_in_period THEN length END) as max_length,
                                    MIN(CASE WHEN was_in_period THEN length END) as min_length,
                                    MAX(CASE WHEN was_in_period THEN weight END) as max_weight,
                                    MIN(CASE WHEN was_in_period THEN weight END) as min_weight,
                                    SUM(CASE WHEN was_in_period THEN weight END) as total_weight
                                FROM period_rolls
                           ),
                           durations AS (
                                SELECT 
                                    EXTRACT(EPOCH FROM (removed_date - added_date)) as duration_seconds
                                FROM rolls 
                                WHERE removed_date IS NOT NULL 
                                    AND added_date <= @endDate 
                                    AND removed_date >= @startDate
                           )
                           SELECT 
                                s.*,
                                MAX(d.duration_seconds) as max_duration_seconds,
                                MIN(d.duration_seconds) as min_duration_seconds
                           FROM stats s
                           CROSS JOIN durations d
                           GROUP BY 
                                s.total_count, s.added_count, s.removed_count, 
                                s.avg_length, s.avg_weight, s.max_length, s.min_length,
                                s.max_weight, s.min_weight, s.total_weight
                           """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@startDate", startDate);
        command.Parameters.AddWithValue("@endDate", endDate);

        await using var reader = await command.ExecuteReaderAsync();
        
        if (!await reader.ReadAsync())
        {
            return new RollStatistics();
        }

        var stats = new RollStatistics
        {
            AddedCount = reader.GetInt32(1),
            RemovedCount = reader.GetInt32(2),
            AverageLength = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
            AverageWeight = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
            MaxLength = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
            MinLength = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
            MaxWeight = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
            MinWeight = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
            TotalWeight = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
            MaxDuration = reader.IsDBNull(10) ? null : TimeSpan.FromSeconds(reader.GetDouble(10)),
            MinDuration = reader.IsDBNull(11) ? null : TimeSpan.FromSeconds(reader.GetDouble(11))
        };

        return stats;
    }
}