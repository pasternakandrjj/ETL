using ETLWebApi.Models;

namespace ETLWebApi.Services
{
    public interface IETLDataService
    {
        Task<ImportResult> ImportDataAsync(CancellationToken cancellationToken = default);

        Task<int?> FindLocationWithHighestAverageTipAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ETLData>> FindLongestTripsByDistanceAsync(int count, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ETLData>> FindLongestTripsByTimeSpentAsync(int count, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ETLData>> GetByPULocationIdAsync(int puLocationId, CancellationToken cancellationToken = default);
    }
}
