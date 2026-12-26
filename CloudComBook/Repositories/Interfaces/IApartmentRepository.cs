using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces;

public interface IApartmentRepository
{
    Task<IEnumerable<Apartment>> GetByHouseIdAsync(int houseId);

    Task<Apartment?> GetByIdAsync(int id);

    Task<int> CreateAsync(Apartment apartment);

    Task<bool> UpdateAsync(Apartment apartment);

    Task<bool> DeleteAsync(int id);

    Task<bool> HasResidentsAsync(int id);

    Task<bool> ExistsAsync(int houseId, string apartmentNumber, int? excludeId = null);
}
