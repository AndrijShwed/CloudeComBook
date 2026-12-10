using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces
{
    public interface IPopulationSnapshotRepository
    {
        Task<IEnumerable<PopulationSnapshot>> GetAllAsync(int communityId);
        Task<PopulationSnapshot?> GetByIdAsync(int id, int communityId);
        Task<IEnumerable<PopulationSnapshot>> SearchAsync(string query, int communityId);
        Task<int> CreateAsync(PopulationSnapshot populationsnapshot);
        Task<bool> UpdateAsync(PopulationSnapshot populationSnapshot, int communityId);
        Task<bool> DeleteAsync(int id, int communityId);
        Task<bool> ExistsForYearAndVillageAsync(int year, string settlementName, int communityId);
        Task<bool> UpdateByYearAndVillageAsync(int year, string settlementName, int population, int communityId);
    }
}
