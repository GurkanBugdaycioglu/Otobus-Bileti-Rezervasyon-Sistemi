using DevExpress.LookAndFeel;
using DevExpress.Skins;
using OtobusBileti.DataAccess.Context;
using OtobusBileti.DataAccess.Repositories;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Concrete;
using OtobusBileti.UI.Forms;
using OtobusBileti.UI.Infrastructure;
using System.IO;
using System.Net.Http;
using System.Text.Json;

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
            var (geminiApiKey, geminiModel) = LoadGeminiSettings();
            ticketService.CleanupExpiredTicketsAsync().GetAwaiter().GetResult();
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var aiAssistantService = new GeminiAiAssistantService(httpClient, tripService, ticketService, geminiApiKey, geminiModel);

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

                    if (!adminForm.LoggedOut)
                        break;

                    authService.Logout();
                }
                else
                {
                    using var customerForm = new CustomerMainForm(tripService, ticketService, aiAssistantService, user);
                    Application.Run(customerForm);

                    if (!customerForm.LoggedOut)
                        break;

                    authService.Logout();
                }
            }
        }
        private static (string ApiKey, string Model) LoadGeminiSettings()
        {
            string apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
            string model = "gemini-3.5-flash-lite";

            string configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json");
            if (!File.Exists(configPath))
                return (apiKey, model);

            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (doc.RootElement.TryGetProperty("Gemini", out var gemini))
            {
                if (string.IsNullOrWhiteSpace(apiKey) && gemini.TryGetProperty("ApiKey", out var keyProp))
                    apiKey = keyProp.GetString() ?? string.Empty;

                if (gemini.TryGetProperty("Model", out var modelProp) && !string.IsNullOrWhiteSpace(modelProp.GetString()))
                    model = modelProp.GetString()!;
            }

            return (apiKey, model);
        }
    }
}