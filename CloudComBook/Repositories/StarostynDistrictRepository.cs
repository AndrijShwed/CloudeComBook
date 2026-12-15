using CloudComBook.API.Data;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.Shared.Models;
using Dapper;

namespace CloudComBook.API.Repositories;

public class StarostynDistrictRepository : IStarostynDistrictRepository
{
    private readonly DbConnectionFactory _db;

    public StarostynDistrictRepository(DbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<StarostynDistrict>> GetAllAsync(int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<StarostynDistrict>(
            "SELECT id AS Id, name AS Name, community_id AS CommunityId " +
            "FROM starostyn_districts WHERE community_id = @communityId ORDER BY name",
            new { communityId });
    }

    public async Task<StarostynDistrict?> GetByIdAsync(int id, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<StarostynDistrict>(
            "SELECT id AS Id, name AS Name, community_id AS CommunityId " +
            "FROM starostyn_districts WHERE id = @id AND community_id = @communityId",
            new { id, communityId });
    }

    public async Task<int> CreateAsync(string name, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "INSERT INTO starostyn_districts (name, community_id) VALUES (@name, @communityId); " +
            "SELECT LAST_INSERT_ID();",
            new { name, communityId });
    }

    public async Task<bool> UpdateAsync(int id, string name, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteAsync(
            "UPDATE starostyn_districts SET name = @name " +
            "WHERE id = @id AND community_id = @communityId",
            new { id, name, communityId }) > 0;
    }

    public async Task<bool> DeleteAsync(int id, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteAsync(
            "DELETE FROM starostyn_districts WHERE id = @id AND community_id = @communityId",
            new { id, communityId }) > 0;
    }

    public async Task<bool> BelongsToCommunityAsync(int id, int communityId)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM starostyn_districts WHERE id = @id AND community_id = @communityId)",
            new { id, communityId });
    }
}
