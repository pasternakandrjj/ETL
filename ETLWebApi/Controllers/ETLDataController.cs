using ETLWebApi.Models;
using ETLWebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ETLWebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ETLDataController : ControllerBase
    {
        private const int TopCount = 100;

        private readonly IETLDataService _service;

        public ETLDataController(IETLDataService service)
        {
            _service = service;
        }

        /// <summary>Imports the CSV file, replacing previously imported data.</summary>
        [HttpPost("ImportData")]
        public async Task<ActionResult<ImportResult>> ImportDataAsync(CancellationToken cancellationToken)
        {
            return Ok(await _service.ImportDataAsync(cancellationToken));
        }

        /// <summary>PULocationID with the highest average tip amount.</summary>
        [HttpGet("LocationWithHighestTipAmount")]
        public async Task<ActionResult<int>> FindLocationWithHighestTipAmountAsync(CancellationToken cancellationToken)
        {
            var location = await _service.FindLocationWithHighestAverageTipAsync(cancellationToken);
            return location is null ? NotFound() : Ok(location.Value);
        }

        /// <summary>Top 100 trips by distance.</summary>
        [HttpGet("LongestTripsByDistance")]
        public Task<IReadOnlyList<ETLData>> FindLongestTripsByDistanceAsync(CancellationToken cancellationToken)
        {
            return _service.FindLongestTripsByDistanceAsync(TopCount, cancellationToken);
        }

        /// <summary>Top 100 trips by time spent travelling.</summary>
        [HttpGet("LongestTripsByTimeSpent")]
        public Task<IReadOnlyList<ETLData>> FindLongestTripsByTimeSpentAsync(CancellationToken cancellationToken)
        {
            return _service.FindLongestTripsByTimeSpentAsync(TopCount, cancellationToken);
        }

        /// <summary>All trips that started at the given pickup location.</summary>
        [HttpGet("SearchByPULocationId")]
        public Task<IReadOnlyList<ETLData>> GetByPULocationIdAsync(int pULocationId, CancellationToken cancellationToken)
        {
            return _service.GetByPULocationIdAsync(pULocationId, cancellationToken);
        }
    }
}
