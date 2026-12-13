using ETLWebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ETLWebApi
{
    public class ETLDbContext : DbContext
    {
        public ETLDbContext(DbContextOptions<ETLDbContext> options) : base(options) { }

        public DbSet<ETLData> ETLDatas { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            var trip = modelBuilder.Entity<ETLData>();

            trip.HasIndex(r => r.PULocationID);
            trip.HasIndex(r => r.PickupDatetime);
            trip.HasIndex(r => r.DropoffDatetime);

            trip.Property(r => r.FareAmount).HasPrecision(10, 2);
            trip.Property(r => r.TipAmount).HasPrecision(10, 2);
            trip.Property(r => r.StoreAndFwdFlag).HasMaxLength(3);

            // Values are stored in UTC; mark them as UTC when reading so JSON gets a "Z" suffix.
            trip.Property(r => r.PickupDatetime).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            trip.Property(r => r.DropoffDatetime).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        }
    }
}
