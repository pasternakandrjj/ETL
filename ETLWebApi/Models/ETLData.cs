namespace ETLWebApi.Models
{
    public class ETLData
    {
        public int Id { get; set; }

        /// <summary>Pickup time in UTC (the source file is in US Eastern time).</summary>
        public DateTime PickupDatetime { get; set; }

        /// <summary>Drop-off time in UTC (the source file is in US Eastern time).</summary>
        public DateTime DropoffDatetime { get; set; }

        /// <summary>Null when the source value is missing.</summary>
        public int? PassengerCount { get; set; }

        public double TripDistance { get; set; }

        /// <summary>"Yes", "No" or null when the source value is missing.</summary>
        public string? StoreAndFwdFlag { get; set; }

        public int PULocationID { get; set; }

        public int DOLocationID { get; set; }

        public decimal FareAmount { get; set; }

        public decimal TipAmount { get; set; }
    }
}
