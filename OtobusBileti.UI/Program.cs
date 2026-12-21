using DevExpress.LookAndFeel;
using DevExpress.Skins;
using OtobusBileti.DataAccess.Context;
using OtobusBileti.DataAccess.Repositories;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Concrete;
using OtobusBileti.UI.Forms;
using OtobusBileti.UI.Infrastructure;

namespace OtobusBileti.UI
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            SkinManager.EnableFormSkins();
            UserLookAndFeel.Default.SetSkinStyle("WXI");
            using var context = new AppDbContext();
            DbSeeder.SeedAsync(context).GetAwaiter().GetResult();
            var busRepo = new Repository<Bus>(context);
            var tripRepo = new Repository<Trip>(context);
            var userRepo = new Repository<User>(context);
            var authService = new AuthService(userRepo);
            var busService = new BusService(busRepo);
            var tripService = new TripService(context, tripRepo);
            var ticketService = new TicketService(context, tripService);

            while (true)
            {
                using var loginForm = new LoginForm(authService);
                if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
                    break;

                var user = loginForm.AuthenticatedUser;

                if (user.Role == UserRole.Admin)
                {
                    using var adminForm = new MainForm(busService, tripService, ticketService);
                    Application.Run(adminForm);
                    break;
                }
                else
                {
                    using var customerForm = new CustomerMainForm(tripService, ticketService, user);
                    Application.Run(customerForm);

                    if (!customerForm.LoggedOut)
                        break;

                    authService.Logout();
                }
            }
        }
    }
}