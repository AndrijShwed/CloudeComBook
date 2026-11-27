using CloudComBook.API.Data;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using CloudComBook.Shared.DTOs;
using Dapper;

namespace CloudComBook.API.Repositories;

public class PopulationRepository : IPopulationRepository
{
    private readonly DbConnectionFactory _db;
    private readonly ICurrentUser _user;

    public PopulationRepository(DbConnectionFactory db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IEnumerable<PopulationSnapshotDto>> GetSnapshotsAsync()
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<PopulationSnapshotDto>(
            @"SELECT ps.settlement_name AS Village,
                     ps.`year` AS Year,
                     ps.population AS Count
              FROM population_snapshot ps
              WHERE (@communityId IS NULL OR ps.community_id = @communityId)
              ORDER BY ps.`year`, ps.settlement_name",
            new { communityId = _user.CommunityId });
    }
}
