using Dapper;
using CloudComBook.API.Data;
using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories;

public class ApartmentRepository : IApartmentRepository
{
    private const string Scope = @"
        (@communityId IS NULL OR h.villagestreetId IN (
            SELECT vs_s.id
            FROM villagestreet vs_s
            JOIN villages v_s ON v_s.id = vs_s.villageId
            WHERE v_s.community_id = @communityId
        ))";

    private const string Select = @"
    SELECT
        a.id AS Id,
        a.house_id AS HouseId,
        a.apartment_number AS ApartmentNumber,
        a.total_rooms AS TotalRooms,
        a.total_area AS TotalArea,
        a.living_area AS LivingArea,
        a.owner_lastname AS OwnerLastName, 
        a.owner_name AS OwnerName, 
        a.owner_surname AS OwnerSurname,
        h.numb_of_house AS HouseNumber,
        h.villagestreetId AS VillageStreetId,
        v.name AS VillageName,
        s.name AS StreetName,
        (
            SELECT COUNT(*)
            FROM people p
            WHERE p.apartment_id = a.id
        ) AS ResidentsCount
    FROM apartments a
    INNER JOIN houses h ON h.idhouses = a.house_id
    LEFT JOIN villagestreet vs ON vs.id = h.villagestreetId
    LEFT JOIN villages v ON v.id = vs.villageId
    LEFT JOIN streets s ON s.id = vs.streetId";

    private readonly DbConnectionFactory _db;
    private readonly ICurrentUser _user;

    public ApartmentRepository(DbConnectionFactory db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IEnumerable<Apartment>> GetByHouseIdAsync(int houseId)
    {
        using var conn = _db.CreateConnection();

        return await conn.QueryAsync<Apartment>(
            $@"{Select}
               WHERE a.house_id = @houseId
                 AND {Scope}
               ORDER BY CAST(a.apartment_number AS UNSIGNED),
                        a.apartment_number",
            new
            {
                houseId,
                communityId = _user.CommunityId
            });
    }

    public async Task<Apartment?> GetByIdAsync(int id)
    {
        using var conn = _db.CreateConnection();

        return await conn.QueryFirstOrDefaultAsync<Apartment>(
            $@"{Select}
               WHERE a.id = @id
                 AND {Scope}",
            new
            {
                id,
                communityId = _user.CommunityId
            });
    }

    public async Task<int> CreateAsync(Apartment apartment)
    {
        using var conn = _db.CreateConnection();

        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO apartments
            (house_id, apartment_number, total_rooms, total_area, living_area, owner_lastname, owner_name, owner_surname)
          VALUES
            (@HouseId, @ApartmentNumber, @TotalRooms, @TotalArea, @LivingArea, @OwnerLastName, @OwnerName, @OwnerSurname);

          SELECT LAST_INSERT_ID();",
            new
            {
                apartment.HouseId,
                ApartmentNumber = apartment.ApartmentNumber.Trim(),
                apartment.TotalRooms,
                apartment.TotalArea,
                apartment.LivingArea
            });
    }

    public async Task<bool> UpdateAsync(Apartment apartment)
    {
        using var conn = _db.CreateConnection();

        var rows = await conn.ExecuteAsync(
            $@"UPDATE apartments a
           INNER JOIN houses h ON h.idhouses = a.house_id
           SET
               a.apartment_number = @ApartmentNumber,
               a.total_rooms = @TotalRooms,
               a.total_area = @TotalArea,
               a.living_area = @LivingArea,
               a.owner_lastname = @OwnerLastName, 
               a.owner_name = @OwnerName, 
               a.owner_surname = @OwnerSurname
           WHERE a.id = @Id
             AND {Scope}",
            new
            {
                apartment.Id,
                ApartmentNumber = apartment.ApartmentNumber.Trim(),
                apartment.TotalRooms,
                apartment.TotalArea,
                apartment.LivingArea,
                apartment.OwnerLastName,
                apartment.OwnerName,
                apartment.OwnerSurname,
                communityId = _user.CommunityId
            });

        return rows > 0;
    }

    public async Task<bool> HasResidentsAsync(int id)
    {
        using var conn = _db.CreateConnection();

        var count = await conn.ExecuteScalarAsync<int>(
            $@"SELECT COUNT(*)
               FROM people p
               INNER JOIN apartments a ON a.id = p.apartment_id
               INNER JOIN houses h ON h.idhouses = a.house_id
               WHERE a.id = @id
                 AND {Scope}",
            new
            {
                id,
                communityId = _user.CommunityId
            });

        return count > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        if (await HasResidentsAsync(id))
        {
            throw new InvalidOperationException(
                "Неможливо видалити квартиру: до неї прив'язані мешканці.");
        }

        using var conn = _db.CreateConnection();

        var rows = await conn.ExecuteAsync(
            $@"DELETE a
               FROM apartments a
               INNER JOIN houses h ON h.idhouses = a.house_id
               WHERE a.id = @id
                 AND {Scope}",
            new
            {
                id,
                communityId = _user.CommunityId
            });

        return rows > 0;
    }

    public async Task<bool> ExistsAsync(
        int houseId,
        string apartmentNumber,
        int? excludeId = null)
    {
        using var conn = _db.CreateConnection();

        var count = await conn.ExecuteScalarAsync<int>(
            $@"SELECT COUNT(*)
               FROM apartments a
               INNER JOIN houses h ON h.idhouses = a.house_id
               WHERE a.house_id = @houseId
                 AND TRIM(a.apartment_number) = TRIM(@apartmentNumber)
                 AND (@excludeId IS NULL OR a.id <> @excludeId)
                 AND {Scope}",
            new
            {
                houseId,
                apartmentNumber = apartmentNumber.Trim(),
                excludeId,
                communityId = _user.CommunityId
            });

        return count > 0;
    }
}
