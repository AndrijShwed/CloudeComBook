using CloudComBook.Shared.Models;
using CloudComBook.API.Repositories.Interfaces;

namespace CloudComBook.API.Services;

public class PopulationSnapshotService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PopulationSnapshotService> _logger;

    public PopulationSnapshotService(
        IServiceProvider serviceProvider,
        ILogger<PopulationSnapshotService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndCreateSnapshotsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка при створенні population snapshot");
            }

            var nextCheck = DateTime.Today.AddDays(1);
            await Task.Delay(nextCheck - DateTime.Now, stoppingToken);
        }
    }

    private async Task CheckAndCreateSnapshotsAsync(CancellationToken stoppingToken)
    {
        var today = DateTime.Now;

        // Запускаємо тільки 31 грудня
        if (today.Month != 12 || today.Day != 31)
            return;

        using var scope = _serviceProvider.CreateScope();
        var personRepo = scope.ServiceProvider.GetRequiredService<IPersonRepository>();
        var snapshotRepo = scope.ServiceProvider.GetRequiredService<IPopulationSnapshotRepository>();
        var communityRepo = scope.ServiceProvider.GetRequiredService<ICommunityRepository>();

        var currentYear = today.Year;
        var communities = await communityRepo.GetAllAsync();
        foreach (var community in communities.Where(c => c.IsActive))
        {
            stoppingToken.ThrowIfCancellationRequested();
            var population = await personRepo.GetPopulationByVillageAsync(community.Id);

            foreach (var (village, count) in population)
            {
                if (await snapshotRepo.ExistsForYearAndVillageAsync(currentYear, village, community.Id))
                {
                    await snapshotRepo.UpdateByYearAndVillageAsync(currentYear, village, count, community.Id);
                    continue;
                }

                await snapshotRepo.CreateAsync(new PopulationSnapshot
                {
                    SettlementName = village,
                    Year = currentYear,
                    Population = count,
                    CommunityId = community.Id,
                    CreatedAt = DateTime.Now
                });
            }
        }

        _logger.LogInformation("Population snapshots for {Year} created or refreshed", currentYear);
    }
}
