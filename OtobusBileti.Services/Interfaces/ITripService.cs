using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.Services.Interfaces
{
    public interface ITripService
    {
        Task<List<Trip>> GetAllTripsWithBusAsync();
        Task<List<Trip>> SearchTripsAsync(string departureCity, string arrivalCity, DateTime date);
        Task<Trip?> GetTripWithDetailsAsync(int tripId);
        Task AddTripAsync(Trip trip);
        Task DeleteTripAsync(int tripId);
        Task<decimal> CalculateTicketPriceAsync(int tripId);
    }
}