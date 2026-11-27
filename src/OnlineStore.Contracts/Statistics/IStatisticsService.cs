namespace OnlineStore.Contracts.Statistics;

public interface IStatisticsService
{
    Task<DashboardDto> GetDashboardAsync(int days, CancellationToken cancellationToken = default);
}
