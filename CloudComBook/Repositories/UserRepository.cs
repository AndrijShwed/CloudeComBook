using Dapper;
using CloudComBook.API.Data;
using CloudComBook.Shared.Models;
using CloudComBook.API.Repositories.Interfaces;

namespace CloudComBook.API.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DbConnectionFactory _db;
    public UserRepository(DbConnectionFactory db) => _db = db;

    public async Task<User?> GetByLoginAsync(string login)
    {
        using var conn = _db.CreateConnection();

        return await conn.QueryFirstOrDefaultAsync<User>(
            @"SELECT
            u.id AS Id,
            u.login AS Login,
            u.password_hash AS PasswordHash,
            u.full_name AS FullName,
            u.short_name AS ShortName,
            u.role AS Role,
            u.is_active AS IsActive,
            u.created_at AS CreatedAt,
            u.position AS Position,
            u.organization AS Organization,
            u.region AS Region,
            u.district AS District,
            u.village AS Village,
            u.street AS Street,
            u.house AS House,
            u.phone AS Phone,
            u.post_index AS PostIndex,
            u.community_id AS CommunityId,
            u.starostyn_district_id AS StarostynDistrictId,
            sd.name AS StarostynDistrictName
        FROM users u
        LEFT JOIN starostyn_districts sd
          ON sd.id = u.starostyn_district_id AND sd.community_id = u.community_id
        WHERE u.login = @login
          AND u.is_active = 1
          AND (u.community_id IS NULL OR u.community_id IN (SELECT id FROM communities WHERE is_active = 1))",
            new { login });
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<User>(
            @"SELECT 
            u.id AS Id,
            u.login AS Login,
            u.password_hash AS PasswordHash,
            u.full_name AS FullName,
            u.role AS Role,
            u.is_active AS IsActive,
            u.created_at AS CreatedAt,
            u.position AS Position,
            u.region AS Region,
            u.district AS District,
            u.village AS Village,
            u.street AS Street,
            u.house AS House,
            u.short_name AS ShortName,
            u.organization AS Organization,
            u.phone AS Phone,
            u.post_index AS PostIndex,
            u.community_id AS CommunityId,
            u.starostyn_district_id AS StarostynDistrictId,
            sd.name AS StarostynDistrictName
          FROM users u
          LEFT JOIN starostyn_districts sd
            ON sd.id = u.starostyn_district_id AND sd.community_id = u.community_id
          WHERE u.id = @id", new { id });
    }

    public async Task<IEnumerable<User>> GetAllAsync(int? communityId = null)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<User>(
            @"SELECT 
        u.id AS Id,
        u.login AS Login,
        u.password_hash AS PasswordHash,
        u.full_name AS FullName,
        u.role AS Role,
        u.is_active AS IsActive,
        u.created_at AS CreatedAt,
        u.position AS Position,
        u.region AS Region,
        u.district AS District,
        u.village AS Village,
        u.street AS Street,
        u.house AS House,
        u.short_name AS ShortName,
        u.organization AS Organization,
        u.phone AS Phone,
        u.post_index AS PostIndex,
        u.community_id AS CommunityId,
        u.starostyn_district_id AS StarostynDistrictId,
        sd.name AS StarostynDistrictName
      FROM users u
      LEFT JOIN starostyn_districts sd
        ON sd.id = u.starostyn_district_id AND sd.community_id = u.community_id
      WHERE (@communityId IS NULL OR u.community_id = @communityId)
      ORDER BY u.login",
            new { communityId });
    }

    public async Task<int> CreateAsync(User user)
    {
        using var conn = _db.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO users (login, password_hash, full_name, role, is_active, created_at, position, community_id, starostyn_district_id)
              VALUES (@Login, @PasswordHash, @FullName, @Role, @IsActive, @CreatedAt, @Position, @CommunityId, @StarostynDistrictId);
              SELECT LAST_INSERT_ID();", user);
    }

    public async Task<bool> UpdateAsync(User user)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.ExecuteAsync(
            @"UPDATE users SET 
          login=@Login,
          full_name=@FullName, 
          role=@Role,
          position=@Position,
          password_hash=@PasswordHash,
          region = @Region,
          district = @District,
          village = @Village,
          street = @Street,
          house = @House,
          short_name = @ShortName,
          organization = @Organization,
          phone = @Phone,
          post_index = @PostIndex,
          community_id = @CommunityId,
          starostyn_district_id = @StarostynDistrictId
          WHERE id=@Id", user);
        return rows > 0;
    }
    public async Task<bool> SetActiveAsync(int id, bool isActive)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE users SET is_active=@isActive WHERE id=@id", new { id, isActive });
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "DELETE FROM users WHERE id=@id", new { id });
        return rows > 0;
    }
}
