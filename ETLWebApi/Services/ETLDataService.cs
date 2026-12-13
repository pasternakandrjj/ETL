using System.Globalization;
using CsvHelper;
using ETLWebApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ETLWebApi.Services
{
    public class ETLDataService : IETLDataService
    {
        private readonly ETLDbContext _context;
        private readonly EtlOptions _options;
        private readonly ILogger<ETLDataService> _logger;

        public ETLDataService(ETLDbContext context, IOptions<EtlOptions> options, ILogger<ETLDataService> logger)
        {
            _context = context;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<ImportResult> ImportDataAsync(CancellationToken cancellationToken = default)
        {
            var sourcePath = ResolvePath(_options.SourceFile);
            var duplicatesPath = ResolvePath(_options.DuplicatesFile);

            // Extract + transform
            TripCsvReader.Result parsed;
            using (var reader = new StreamReader(sourcePath))
            {
                parsed = TripCsvReader.Read(reader);
            }

            var split = TripDeduplicator.Split(parsed.Rows);
            await WriteDuplicatesAsync(duplicatesPath, split.Duplicates, cancellationToken);

            // Load: replace the previous import in one transaction, so running the import twice
            // does not double the data.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.ETLDatas.ExecuteDeleteAsync(cancellationToken);

            var previousAutoDetect = _context.ChangeTracker.AutoDetectChangesEnabled;
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            try
            {
                foreach (var batch in split.Unique.Chunk(Math.Max(1, _options.BatchSize)))
                {
                    _context.ETLDatas.AddRange(batch);
                    await _context.SaveChangesAsync(cancellationToken);
                    _context.ChangeTracker.Clear();
                }
            }
            finally
            {
                _context.ChangeTracker.AutoDetectChangesEnabled = previousAutoDetect;
            }

            await transaction.CommitAsync(cancellationToken);

            var result = new ImportResult(parsed.RowsRead, parsed.RowsSkipped, split.Duplicates.Count, split.Unique.Count, duplicatesPath);
            _logger.LogInformation(
                "Import finished: {RowsRead} read, {RowsSkipped} skipped, {Duplicates} duplicates removed, {Imported} imported",
                result.RowsRead, result.RowsSkipped, result.DuplicatesRemoved, result.RowsImported);
            return result;
        }

        public async Task<int?> FindLocationWithHighestAverageTipAsync(CancellationToken cancellationToken = default)
        {
            var top = await _context.ETLDatas
                .GroupBy(d => d.PULocationID)
                .Select(g => new { PULocationID = g.Key, AverageTip = g.Average(d => d.TipAmount) })
                .OrderByDescending(x => x.AverageTip)
                .FirstOrDefaultAsync(cancellationToken);

            return top?.PULocationID;
        }

        public async Task<IReadOnlyList<ETLData>> FindLongestTripsByDistanceAsync(int count, CancellationToken cancellationToken = default)
        {
            return await _context.ETLDatas
                .AsNoTracking()
                .OrderByDescending(d => d.TripDistance)
                .Take(count)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ETLData>> FindLongestTripsByTimeSpentAsync(int count, CancellationToken cancellationToken = default)
        {
            // Duration is computed and sorted by SQL Server instead of loading the whole table.
            return await _context.ETLDatas
                .AsNoTracking()
                .OrderByDescending(d => EF.Functions.DateDiffSecond(d.PickupDatetime, d.DropoffDatetime))
                .Take(count)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ETLData>> GetByPULocationIdAsync(int puLocationId, CancellationToken cancellationToken = default)
        {
            return await _context.ETLDatas
                .AsNoTracking()
                .Where(d => d.PULocationID == puLocationId)
                .ToListAsync(cancellationToken);
        }

        private static async Task WriteDuplicatesAsync(string path, IReadOnlyList<ETLData> duplicates, CancellationToken cancellationToken)
        {
            await using var writer = new StreamWriter(path);
            await using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
            await csv.WriteRecordsAsync(duplicates, cancellationToken);
        }

        private static string ResolvePath(string path) =>
            Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
    }
}
