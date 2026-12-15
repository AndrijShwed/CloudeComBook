using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces;

public interface IStarostynDistrictRepository
{
    Task<IEnumerable<StarostynDistrict>> GetAllAsync(int communityId);
    Task<StarostynDistrict?> GetByIdAsync(int id, int communityId);
    Task<int> CreateAsync(string name, int communityId);
    Task<bool> UpdateAsync(int id, string name, int communityId);
    Task<bool> DeleteAsync(int id, int communityId);
    Task<bool> BelongsToCommunityAsync(int id, int communityId);
}
