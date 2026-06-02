using Journey.Models;
using Microsoft.EntityFrameworkCore;

namespace Journey.Data
{
    public class JourneyContext : DbContext
    {
        public JourneyContext()
        {
        }

        public JourneyContext(DbContextOptions<JourneyContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<JourneyRecord> JourneyRecords => Set<JourneyRecord>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite("Data Source=journey.sqlite");
            }

            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Location>(entity =>
            {
                entity.ToTable("Locations");

                entity.HasKey(location => location.Id);

                entity.Property(location => location.Name)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(location => location.Country)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(location => location.CountryCode)
                    .HasMaxLength(10)
                    .IsRequired();

                entity.Property(location => location.TimeZoneId)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(location => location.IsActive)
                    .IsRequired();

                entity.HasIndex(location => new { location.Name, location.CountryCode })
                    .IsUnique();
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(user => user.Id);

                entity.Property(user => user.Name)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(user => user.Email)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(user => user.PasswordHash)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(user => user.Role)
                    .HasConversion<string>()
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(user => user.IsActive)
                    .IsRequired();

                entity.Property(user => user.CreatedAtUtc)
                    .IsRequired();

                entity.HasIndex(user => user.Email)
                    .IsUnique();

                entity.HasOne(user => user.BaseLocation)
                    .WithMany(location => location.Users)
                    .HasForeignKey(user => user.BaseLocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<JourneyRecord>(entity =>
            {
                entity.ToTable("JourneyRecords", tableBuilder =>
                {
                    tableBuilder.HasCheckConstraint(
                        "CK_JourneyRecords_EndedAtUtc",
                        "\"EndedAtUtc\" IS NULL OR \"EndedAtUtc\" >= \"StartedAtUtc\"");
                });

                entity.HasKey(record => record.Id);

                entity.Property(record => record.WorkContext)
                    .HasConversion<string>()
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(record => record.StartedAtUtc)
                    .IsRequired();

                entity.Property(record => record.EndedAtUtc);

                entity.Property(record => record.CreatedAtUtc)
                    .IsRequired();

                entity.HasIndex(record => new { record.UserId, record.StartedAtUtc });

                entity.HasIndex(record => record.UserId, "IX_JourneyRecords_UserId_Open_Unique")
                    .IsUnique()
                    .HasFilter("\"EndedAtUtc\" IS NULL");

                entity.HasOne(record => record.User)
                    .WithMany(user => user.JourneyRecords)
                    .HasForeignKey(record => record.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(record => record.Location)
                    .WithMany(location => location.JourneyRecords)
                    .HasForeignKey(record => record.LocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
