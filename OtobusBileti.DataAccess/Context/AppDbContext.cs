using Microsoft.EntityFrameworkCore;
using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.DataAccess.Context
{
    public class AppDbContext : DbContext
    {
        private readonly string _connectionString;

        public AppDbContext()
        {
            _connectionString = @"Server=(localdb)\mssqllocaldb;Database=OtobusBiletiDb;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        public AppDbContext(string connectionString)
        {
            _connectionString = connectionString;
        }

        public DbSet<Bus> Buses => Set<Bus>();
        public DbSet<Passenger> Passengers => Set<Passenger>();
        public DbSet<Trip> Trips => Set<Trip>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<User> Users => Set<User>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(_connectionString);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Bus>(entity =>
            {
                entity.Property(b => b.PlateNumber).IsRequired().HasMaxLength(15);
                entity.HasIndex(b => b.PlateNumber).IsUnique();
                entity.Property(b => b.BrandModel).IsRequired().HasMaxLength(60);
                entity.Ignore(b => b.SeatCapacity);
            });

            modelBuilder.Entity<Passenger>(entity =>
            {
                entity.Property(p => p.NationalId).IsRequired().HasMaxLength(11).IsFixedLength();
                entity.HasIndex(p => p.NationalId).IsUnique();
                entity.Property(p => p.FirstName).IsRequired().HasMaxLength(50);
                entity.Property(p => p.LastName).IsRequired().HasMaxLength(50);
                entity.Property(p => p.PhoneNumber).HasMaxLength(15);
                entity.Property(p => p.Gender).IsRequired().HasMaxLength(1);
                entity.Ignore(p => p.FullName);
            });

            modelBuilder.Entity<Trip>(entity =>
            {
                entity.Property(t => t.DepartureCity).IsRequired().HasMaxLength(40);
                entity.Property(t => t.ArrivalCity).IsRequired().HasMaxLength(40);
                entity.Property(t => t.BasePrice).HasColumnType("decimal(10,2)");
                entity.Ignore(t => t.RouteSummary);

                entity.HasOne(t => t.Bus)
                      .WithMany(b => b.Trips)
                      .HasForeignKey(t => t.BusId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Ticket>(entity =>
            {
                entity.Property(tk => tk.PnrCode).IsRequired().HasMaxLength(10);
                entity.HasIndex(tk => tk.PnrCode).IsUnique();
                entity.Property(tk => tk.FinalPrice).HasColumnType("decimal(10,2)");

                entity.HasOne(tk => tk.Trip)
                      .WithMany(t => t.Tickets)
                      .HasForeignKey(tk => tk.TripId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(tk => tk.Passenger)
                      .WithMany(p => p.Tickets)
                      .HasForeignKey(tk => tk.PassengerId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(tk => tk.User)
                      .WithMany(u => u.Tickets)
                      .HasForeignKey(tk => tk.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(u => u.Email).IsRequired().HasMaxLength(120);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(200);
                entity.Property(u => u.PasswordSalt).IsRequired().HasMaxLength(100);

                entity.HasOne(u => u.Passenger)
                      .WithMany()
                      .HasForeignKey(u => u.PassengerId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}