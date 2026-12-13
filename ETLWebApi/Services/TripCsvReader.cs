using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ETLWebApi.Models;

namespace ETLWebApi.Services
{
    /// <summary>
    /// Extract + transform step: reads NYC taxi trip rows from CSV, keeps the needed columns,
    /// converts timestamps from US Eastern time to UTC and normalizes values.
    /// </summary>
    public static class TripCsvReader
    {
        private const string DateFormat = "M/d/yyyy H:mm";

        public static TimeZoneInfo EasternTimeZone { get; } = FindEasternTimeZone();

        public record Result(IReadOnlyList<ETLData> Rows, int RowsRead, int RowsSkipped);

        public static Result Read(TextReader reader)
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                TrimOptions = TrimOptions.Trim,
            };

            using var csv = new CsvReader(reader, config);
            csv.Read();
            csv.ReadHeader();

            var rows = new List<ETLData>();
            int read = 0, skipped = 0;

            while (csv.Read())
            {
                read++;
                if (TryParseRow(csv, out var trip))
                    rows.Add(trip);
                else
                    skipped++;
            }

            return new Result(rows, read, skipped);
        }

        private static bool TryParseRow(CsvReader csv, out ETLData trip)
        {
            trip = new ETLData();

            if (!TryParseEasternAsUtc(csv.GetField("tpep_pickup_datetime"), out var pickup) ||
                !TryParseEasternAsUtc(csv.GetField("tpep_dropoff_datetime"), out var dropoff) ||
                !int.TryParse(csv.GetField("PULocationID"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var puLocation) ||
                !int.TryParse(csv.GetField("DOLocationID"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var doLocation) ||
                !double.TryParse(csv.GetField("trip_distance"), NumberStyles.Float, CultureInfo.InvariantCulture, out var distance) ||
                !decimal.TryParse(csv.GetField("fare_amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var fare) ||
                !decimal.TryParse(csv.GetField("tip_amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var tip))
            {
                return false;
            }

            trip.PickupDatetime = pickup;
            trip.DropoffDatetime = dropoff;
            trip.PULocationID = puLocation;
            trip.DOLocationID = doLocation;
            trip.TripDistance = distance;
            trip.FareAmount = fare;
            trip.TipAmount = tip;
            trip.PassengerCount = int.TryParse(csv.GetField("passenger_count"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var passengers)
                ? passengers
                : null;
            trip.StoreAndFwdFlag = MapStoreAndFwdFlag(csv.GetField("store_and_fwd_flag"));
            return true;
        }

        public static string? MapStoreAndFwdFlag(string? value) => value?.Trim().ToUpperInvariant() switch
        {
            "N" => "No",
            "Y" => "Yes",
            _ => null,
        };

        public static bool TryParseEasternAsUtc(string? value, out DateTime utc)
        {
            utc = default;
            if (!DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
                return false;

            // Local times skipped by the spring-forward DST switch do not exist.
            if (EasternTimeZone.IsInvalidTime(local))
                return false;

            utc = TimeZoneInfo.ConvertTimeToUtc(local, EasternTimeZone);
            return true;
        }

        private static TimeZoneInfo FindEasternTimeZone()
        {
            // IANA id works on Linux/macOS and on Windows with ICU; the Windows id is a fallback.
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
            }
        }
    }
}
