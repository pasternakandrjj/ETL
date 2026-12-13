using ETLWebApi.Models;

namespace ETLWebApi.Services
{
    public static class TripDeduplicator
    {
        public record Result(IReadOnlyList<ETLData> Unique, IReadOnlyList<ETLData> Duplicates);

        /// <summary>
        /// Treats trips with the same pickup time, drop-off time and passenger count as duplicates.
        /// Keeps the first occurrence of each group and returns the rest as duplicates.
        /// </summary>
        public static Result Split(IEnumerable<ETLData> trips)
        {
            var seen = new HashSet<(DateTime, DateTime, int?)>();
            var unique = new List<ETLData>();
            var duplicates = new List<ETLData>();

            foreach (var trip in trips)
            {
                if (seen.Add((trip.PickupDatetime, trip.DropoffDatetime, trip.PassengerCount)))
                    unique.Add(trip);
                else
                    duplicates.Add(trip);
            }

            return new Result(unique, duplicates);
        }
    }
}
