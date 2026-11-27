using CloudComBook.Shared.DTOs;

namespace CloudComBook.API.Repositories.Interfaces;

public interface IPopulationRepository
{
    Task<IEnumerable<PopulationSnapshotDto>> GetSnapshotsAsync();
}
