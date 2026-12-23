using CloudComBook.Shared.Models;

namespace CloudComBook.API.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<DashboardStatistics> GetStatisticsAsync();
}
