using CloudComBook.API.Data;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using CloudComBook.Shared.Models;
using Dapper;

namespace CloudComBook.API.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly DbConnectionFactory _db;
    private readonly ICurrentUser _user;

    public DashboardRepository(
        DbConnectionFactory db,
        ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<DashboardStatistics> GetStatisticsAsync()
    {
        using var conn = _db.CreateConnection();

        var communityId = _user.CommunityId;

        var sql = @"
            SELECT
                (
                    SELECT COUNT(*)
                    FROM people p
                    INNER JOIN villagestreet vs
                        ON p.villagestreetId = vs.id
                    INNER JOIN villages v
                        ON vs.villageId = v.id
                    WHERE p.registr = 'так'
                      AND (@communityId IS NULL
                           OR v.community_id = @communityId)
                ) AS PeopleCount,

                (
                    SELECT COUNT(*)
                    FROM houses h
                    WHERE @communityId IS NULL
                       OR h.villagestreetId IN (
                            SELECT vs.id
                            FROM villagestreet vs
                            INNER JOIN villages v
                                ON vs.villageId = v.id
                            WHERE v.community_id = @communityId
                       )
                ) AS HousesCount,

                (
                    SELECT COUNT(*)
                    FROM villages v
                    WHERE @communityId IS NULL
                       OR v.community_id = @communityId
                ) AS VillagesCount;
        ";

        return await conn.QueryFirstAsync<DashboardStatistics>(
            sql,
            new { communityId });
    }
}
