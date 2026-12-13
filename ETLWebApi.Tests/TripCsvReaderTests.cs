using ETLWebApi.Services;

namespace ETLWebApi.Tests
{
    public class TripCsvReaderTests
    {
        private const string Header =
            "VendorID,tpep_pickup_datetime,tpep_dropoff_datetime,passenger_count,trip_distance,RatecodeID,store_and_fwd_flag,PULocationID,DOLocationID,payment_type,fare_amount,extra,mta_tax,tip_amount,tolls_amount,improvement_surcharge,total_amount,congestion_surcharge";

        private static TripCsvReader.Result ReadRows(params string[] rows) =>
            TripCsvReader.Read(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

        [Fact]
        public void Read_MapsColumnsAndConvertsWinterTimeToUtc()
        {
            var result = ReadRows("1,1/1/2020 0:28,1/1/2020 0:33,1,1.2,1,N,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5");

            var trip = Assert.Single(result.Rows);
            Assert.Equal(new DateTime(2020, 1, 1, 5, 28, 0, DateTimeKind.Utc), trip.PickupDatetime); // EST = UTC-5
            Assert.Equal(new DateTime(2020, 1, 1, 5, 33, 0, DateTimeKind.Utc), trip.DropoffDatetime);
            Assert.Equal(1, trip.PassengerCount);
            Assert.Equal(1.2, trip.TripDistance);
            Assert.Equal("No", trip.StoreAndFwdFlag);
            Assert.Equal(238, trip.PULocationID);
            Assert.Equal(239, trip.DOLocationID);
            Assert.Equal(6m, trip.FareAmount);
            Assert.Equal(1.47m, trip.TipAmount);
        }

        [Fact]
        public void Read_ConvertsSummerTimeToUtc()
        {
            var result = ReadRows("1,7/1/2020 12:00,7/1/2020 12:30,1,1,1,N,1,2,1,6,0,0.5,1,0,0.3,8,0");

            Assert.Equal(new DateTime(2020, 7, 1, 16, 0, 0, DateTimeKind.Utc), Assert.Single(result.Rows).PickupDatetime); // EDT = UTC-4
        }

        [Fact]
        public void Read_KeepsMissingOptionalValuesAsNull()
        {
            var result = ReadRows("1,1/1/2020 0:28,1/1/2020 0:33,,1.2,1,,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5");

            var trip = Assert.Single(result.Rows);
            Assert.Null(trip.PassengerCount);
            Assert.Null(trip.StoreAndFwdFlag);
        }

        [Fact]
        public void Read_SkipsRowsWithInvalidRequiredValues()
        {
            var result = ReadRows(
                "1,not-a-date,1/1/2020 0:33,1,1.2,1,N,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5",
                "1,3/8/2020 2:30,3/8/2020 2:45,1,1.2,1,N,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5", // skipped by DST
                "1,1/1/2020 0:28,1/1/2020 0:33,1,abc,1,N,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5",
                "1,1/1/2020 0:28,1/1/2020 0:33,1,1.2,1,N,238,239,1,6,3,0.5,1.47,0,0.3,11.27,2.5");

            Assert.Equal(4, result.RowsRead);
            Assert.Equal(3, result.RowsSkipped);
            Assert.Single(result.Rows);
        }

        [Theory]
        [InlineData("N", "No")]
        [InlineData("Y", "Yes")]
        [InlineData(" y ", "Yes")]
        [InlineData("", null)]
        [InlineData(null, null)]
        public void MapStoreAndFwdFlag_MapsKnownValues(string? input, string? expected)
        {
            Assert.Equal(expected, TripCsvReader.MapStoreAndFwdFlag(input));
        }
    }
}
