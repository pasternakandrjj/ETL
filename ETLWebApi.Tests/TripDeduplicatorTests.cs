using ETLWebApi.Models;
using ETLWebApi.Services;

namespace ETLWebApi.Tests
{
    public class TripDeduplicatorTests
    {
        private static readonly DateTime Pickup = new(2020, 1, 1, 5, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Dropoff = Pickup.AddMinutes(10);

        [Fact]
        public void Split_KeepsFirstOccurrenceOfEachDuplicateGroup()
        {
            var first = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = 1, TripDistance = 1 };
            var second = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = 1, TripDistance = 2 };
            var third = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = 1, TripDistance = 3 };
            var other = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = 2 };

            var result = TripDeduplicator.Split(new[] { first, second, other, third });

            Assert.Equal(new[] { first, other }, result.Unique);
            Assert.Equal(new[] { second, third }, result.Duplicates);
        }

        [Fact]
        public void Split_TreatsMissingPassengerCountAsPartOfTheKey()
        {
            var a = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = null };
            var b = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = null };
            var c = new ETLData { PickupDatetime = Pickup, DropoffDatetime = Dropoff, PassengerCount = 0 };

            var result = TripDeduplicator.Split(new[] { a, b, c });

            Assert.Equal(new[] { a, c }, result.Unique);
            Assert.Equal(new[] { b }, result.Duplicates);
        }
    }
}
