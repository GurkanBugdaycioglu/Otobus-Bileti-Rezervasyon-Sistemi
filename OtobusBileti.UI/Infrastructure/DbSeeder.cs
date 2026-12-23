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

            if (!await context.Users.AnyAsync())
            {
                var (adminHash, adminSalt) = AuthService.CreatePasswordHash("admin123");
                var (customerHash, customerSalt) = AuthService.CreatePasswordHash("123456");

                var users = new List<User>
                {
                    new User
                    {
                        FullName = "Sistem Yöneticisi",
                        Email = "admin@admin.com",
                        PasswordHash = adminHash,
                        PasswordSalt = adminSalt,
                        Role = UserRole.Admin
                    },
                    new User
                    {
                        FullName = "Örnek Müşteri",
                        Email = "123@123.com",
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