using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces;

public interface IPersonRepository
{
    Task<IEnumerable<Person>> GetAllAsync(
        string? lastName = null,
        string? name = null,
        string? surname = null,
        string? sex = null,
        string? status = null,
        string? registr = null,
        int? villageId = null,
        int? streetId = null,
        string? houseNumb = null,
        int? apartmentId = null,
        int? ageFrom = null,
        int? ageTo = null,
        int? starostynDistrictId = null,
        int? statusYear = null,
        string? description = null
    );

    Task<Person?> GetByIdAsync(int id);
    Task<IEnumerable<Person>> GetByVillageStreetIdAsync(int villageStreetId);
    Task<IEnumerable<Person>> SearchAsync(string query);
    Task<int> CreateAsync(Person person);
    Task<bool> UpdateAsync(Person person);
    Task<bool> DeleteAsync(int id);
    Task<Dictionary<string, int>> GetPopulationByVillageAsync(int? communityId = null);
    Task<bool> ExistsAsync(string lastName, string name, string? surname, DateTime? dateOfBirth);
    Task<IEnumerable<Person>> GetByAddressAsync(int villageStreetId, string numbOfHouse, int? id);

    Task<string?> ValidateAddressAsync(Person person);
    Task<IEnumerable<Person>> GetFamilyMembersAsync(Person person);
}