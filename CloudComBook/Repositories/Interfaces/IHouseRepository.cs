using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces
{
    public interface IHouseRepository
    {
        Task<IEnumerable<House>> GetAllAsync(
            int? villageId = null,
            int? streetId = null,
            string? houseNumb = null,
            int? starostynDistrictId = null);
        Task<House?> GetByIdAsync(int id);
        Task<IEnumerable<House>> GetByVillageStreetIdAsync(int villageStreetId);
        Task<IEnumerable<House>> SearchAsync(
                        int? villageId = null,
                        int? streetId = null,
                        string? houseNumber = null,
                        string? lastName = null,
                        string? name = null,
                        string? surname = null);
        Task<int> CreateAsync(House house);
        Task<bool> UpdateAsync(House house);
        Task<bool> DeleteAsync(int id);
        Task<bool> ExistsAsync(int villageStreetId, string numbOfHouse);
        Task<IEnumerable<(string Village, decimal TotalArea, decimal LivingArea)>> GetAreaByVillageAsync();
        Task<IEnumerable<dynamic>> GetRoomCountByVillageAsync();
        Task<bool> HasRegisteredPeopleAsync(int id);
        Task<IEnumerable<House>> GetByVillageIdAsync(int villageId);
    }
}
