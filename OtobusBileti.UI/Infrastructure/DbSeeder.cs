using Microsoft.EntityFrameworkCore;
using OtobusBileti.DataAccess.Context;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Concrete;

namespace OtobusBileti.UI.Infrastructure
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            await context.Database.MigrateAsync();

            if (!await context.Buses.AnyAsync())
            {
                var buses = new List<Bus>
                {
                    new Bus
                    {
                        PlateNumber = "34 IST 001",
                        BrandModel = "Mercedes-Benz Travego 16",
                        LayoutType = SeatLayoutType.TwoPlusOne,
                        SeatCount = 40
                    },
                    new Bus
                    {
                        PlateNumber = "06 ANK 002",
                        BrandModel = "MAN Lion's Coach",
                        LayoutType = SeatLayoutType.TwoPlusTwo,
                        SeatCount = 46
                    },
                    new Bus
                    {
                        PlateNumber = "35 IZM 003",
                        BrandModel = "Neoplan Tourliner",
                        LayoutType = SeatLayoutType.TwoPlusOne,
                        SeatCount = 38
                    }
                };

                await context.Buses.AddRangeAsync(buses);
                await context.SaveChangesAsync();
            }

            if (!await context.Trips.AnyAsync())
            {
                var buses = await context.Buses.ToListAsync();
                var tomorrow = DateTime.Today.AddDays(1);

                var trips = new List<Trip>
                {
                    new Trip
                    {
                        DepartureCity = "İstanbul",
                        ArrivalCity = "Ankara",
                        DepartureTime = tomorrow.AddHours(9),
                        EstimatedArrivalTime = tomorrow.AddHours(14.5),
                        BasePrice = 650m,
                        BusId = buses[0].Id
                    },
                    new Trip
                    {
                        DepartureCity = "Ankara",
                        ArrivalCity = "İstanbul",
                        DepartureTime = tomorrow.AddHours(15),
                        EstimatedArrivalTime = tomorrow.AddHours(20.5),
                        BasePrice = 600m,
                        BusId = buses[1].Id
                    },
                    new Trip
                    {
                        DepartureCity = "İstanbul",
                        ArrivalCity = "İzmir",
                        DepartureTime = tomorrow.AddHours(12),
                        EstimatedArrivalTime = tomorrow.AddHours(18),
                        BasePrice = 750m,
                        BusId = buses[2].Id
                    }
                };

                await context.Trips.AddRangeAsync(trips);
                await context.SaveChangesAsync();
            }

            if (!await context.Users.AnyAsync())
            {
                var (adminHash, adminSalt) = AuthService.CreatePasswordHash("Admin123!");
                var (customerHash, customerSalt) = AuthService.CreatePasswordHash("Musteri123!");

                var users = new List<User>
                {
                    new User
                    {
                        FullName = "Sistem Yöneticisi",
                        Email = "admin@otobusbileti.com",
                        PasswordHash = adminHash,
                        PasswordSalt = adminSalt,
                        Role = UserRole.Admin
                    },
                    new User
                    {
                        FullName = "Örnek Müşteri",
                        Email = "musteri@otobusbileti.com",
                        PasswordHash = customerHash,
                        PasswordSalt = customerSalt,
                        Role = UserRole.Customer
                    }
                };

                await context.Users.AddRangeAsync(users);
                await context.SaveChangesAsync();
            }
        }
    }
}