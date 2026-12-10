using CloudComBook.API.Data;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.Shared.Models;
using Dapper;

namespace CloudComBook.API.Repositories;

public class PopulationSnapshotRepository : IPopulationSnapshotRepository
{
    private const string Columns = @"
        id AS Id,
        settlement_name AS SettlementName,
        year AS Year,
        population AS Population,
        created_at AS CreatedAt,
        community_id AS CommunityId";

    private readonly DbConnectionFactory _db;

    public PopulationSnapshotRepository(DbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<PopulationSnapshot>> GetAllAsync(int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<PopulationSnapshot>(
            $"SELECT {Columns} FROM population_snapshot WHERE community_id = @communityId ORDER BY year, id",
            new { communityId });
    }

    public async Task<PopulationSnapshot?> GetByIdAsync(int id, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<PopulationSnapshot>(
            $"SELECT {Columns} FROM population_snapshot WHERE id = @id AND community_id = @communityId",
            new { id, communityId });
    }

    public async Task<IEnumerable<PopulationSnapshot>> SearchAsync(string query, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<PopulationSnapshot>(
            $@"SELECT {Columns} FROM population_snapshot
               WHERE year LIKE @q AND community_id = @communityId
               ORDER BY year LIMIT 50",
            new { q = $"%{query}%", communityId });
    }

    public async Task<int> CreateAsync(PopulationSnapshot snapshot)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO population_snapshot
                (settlement_name, year, population, created_at, community_id)
              VALUES
                (@SettlementName, @Year, @Population, @CreatedAt, @CommunityId);
              SELECT LAST_INSERT_ID();",
            snapshot);
    }

    public async Task<bool> UpdateAsync(PopulationSnapshot snapshot, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteAsync(
            @"UPDATE population_snapshot SET
                settlement_name = @SettlementName,
                year = @Year,
                population = @Population,
                created_at = @CreatedAt
              WHERE id = @Id AND community_id = @communityId",
            new
            {
                snapshot.SettlementName,
                snapshot.Year,
                snapshot.Population,
                snapshot.CreatedAt,
                snapshot.Id,
                communityId
            }) > 0;
    }

    public async Task<bool> DeleteAsync(int id, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteAsync(
            "DELETE FROM population_snapshot WHERE id = @id AND community_id = @communityId",
            new { id, communityId }) > 0;
    }

    public async Task<bool> ExistsForYearAndVillageAsync(int year, string settlementName, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM population_snapshot
              WHERE year = @year AND settlement_name = @settlementName AND community_id = @communityId",
            new { year, settlementName, communityId }) > 0;
    }

    public async Task<bool> UpdateByYearAndVillageAsync(
        int year, string settlementName, int population, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteAsync(
            @"UPDATE population_snapshot
              SET population = @population, created_at = @createdAt
              WHERE year = @year AND settlement_name = @settlementName AND community_id = @communityId",
            new { year, settlementName, population, communityId, createdAt = DateTime.Now }) > 0;
    }
}
