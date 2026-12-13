using ETLWebApi.Services;

namespace ETLWebApi.Tests
{
    /// <summary>Checks the extract/transform steps against the sample file shipped with the API.</summary>
    public class SampleFileTests
    {
        [Fact]
        public void SampleFile_ProducesExpectedCounts()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "sample-cab-data.csv");
            using var reader = new StreamReader(path);

            var parsed = TripCsvReader.Read(reader);
            var split = TripDeduplicator.Split(parsed.Rows);

            Assert.Equal(30000, parsed.RowsRead);
            Assert.Equal(0, parsed.RowsSkipped);
            Assert.Equal(17097, split.Duplicates.Count);
            Assert.Equal(12903, split.Unique.Count);
        }
    }
}
