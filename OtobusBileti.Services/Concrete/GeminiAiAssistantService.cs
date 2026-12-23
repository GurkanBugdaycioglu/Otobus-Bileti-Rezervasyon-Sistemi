using System.Text;
using System.Text.Json;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.Services.Concrete
{
    public class GeminiAiAssistantService : IAiAssistantService
    {
        private readonly HttpClient _httpClient;
        private readonly ITripService _tripService;
        private readonly ITicketService _ticketService;
        private readonly string _apiKey;
        private readonly string _model;

        public GeminiAiAssistantService(
            HttpClient httpClient,
            ITripService tripService,
            ITicketService ticketService,
            string apiKey,
            string model = "gemini-3.5-flash-lite")
        {
            _httpClient = httpClient;
            _tripService = tripService;
            _ticketService = ticketService;
            _apiKey = apiKey?.Trim() ?? string.Empty;
            _model = string.IsNullOrWhiteSpace(model)? "gemini-3.5-flash-lite" : model.Trim().Replace("models/", "", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<string> AskAsync(string userQuestion, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userQuestion))
                throw new BusinessRuleException("Lütfen bir soru veya arama isteği yazın.");

            if (string.IsNullOrWhiteSpace(_apiKey) || _apiKey.StartsWith("BURAYA_"))
                throw new BusinessRuleException(
                    "Gemini API anahtarı yapılandırılmamış. OtobusBileti.UI/appsettings.Development.json dosyasını veya GEMINI_API_KEY ortam değişkenini kontrol edin.");

            string tripsContext = await BuildTripsContextAsync();
            string prompt =
                "Sen bir otobüs bileti rezervasyon sistemi asistanısın. " +
                "Yalnızca aşağıdaki güncel sefer verilerine ve genel iptal/bilet kurallarına göre kısa, net ve Türkçe yanıt ver. " +
                "Verilerde olmayan bir sefer veya fiyat uydurma. " +
                "Kural: Kalkış saati geçmemiş aktif biletler PNR kodu ile iptal edilebilir.\n\n" +
                $"Güncel Sefer Verileri (Bugün: {DateTime.Now:dd.MM.yyyy HH:mm}):\n{tripsContext}\n\n" +
                $"Kullanıcı Sorusu: {userQuestion.Trim()}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            string jsonPayload = JsonSerializer.Serialize(requestBody);
            string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
            string responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new BusinessRuleException($"HTTP {(int)response.StatusCode} | Model: '{_model}' | Detay: {responseJson}");

            return ExtractResponseText(responseJson);
        }

        private async Task<string> BuildTripsContextAsync()
        {
            var allTrips = await _tripService.GetAllTripsWithBusAsync();
            var upcomingTrips = allTrips.Where(t => t.DepartureTime > DateTime.Now).ToList();

            if (upcomingTrips.Count == 0)
                return "Şu anda planlanmış gelecek sefer bulunmuyor.";

            var lines = new List<string>();
            foreach (var trip in upcomingTrips)
            {
                var occupied = await _ticketService.GetOccupiedSeatsAsync(trip.Id);
                int availableSeats = Math.Max(0, trip.Bus.SeatCapacity - occupied.Count);
                string layout = trip.Bus.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2";
                decimal finalPrice = Math.Round(trip.BasePrice * trip.Bus.CalculateComfortMultiplier(), 2);

                lines.Add(
                    $"- {trip.DepartureCity} -> {trip.ArrivalCity} | " +
                    $"Kalkış: {trip.DepartureTime:dd.MM.yyyy HH:mm} | " +
                    $"Tahmini Varış: {trip.EstimatedArrivalTime:dd.MM.yyyy HH:mm} | " +
                    $"Otobüs: {trip.Bus.BrandModel} ({layout}) | " +
                    $"Boş Koltuk: {availableSeats}/{trip.Bus.SeatCapacity} | " +
                    $"Fiyat: {finalPrice:N2} TL");
            }

            return string.Join(Environment.NewLine, lines);
        }

        private static string ExtractResponseText(string responseJson)
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.GetArrayLength() == 0)
            {
                return "Yapay zeka yanıtı çözümlenemedi.";
            }

            var candidate = candidates[0];
            if (!candidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts))
            {
                return "Yapay zeka yanıtı çözümlenemedi.";
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("thought", out var thoughtProp) && thoughtProp.GetBoolean())
                    continue;

                if (part.TryGetProperty("text", out var textProp))
                {
                    var chunk = textProp.GetString();
                    if (!string.IsNullOrEmpty(chunk))
                        sb.Append(chunk);
                }
            }

            string result = sb.ToString().Trim();
            return string.IsNullOrEmpty(result) ? "Boş yanıt alındı." : result;
        }
    }
}