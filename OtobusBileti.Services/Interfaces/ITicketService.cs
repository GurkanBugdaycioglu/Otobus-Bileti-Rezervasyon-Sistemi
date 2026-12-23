using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.Services.Interfaces
{
    public interface ITicketService
    {
        Task<List<Ticket>> GetTicketsByTripAsync(int tripId);
        Task<List<Ticket>> GetAllTicketsWithDetailsAsync();
        Task<List<Ticket>> GetTicketsByUserAsync(int userId);
        Task<List<int>> GetOccupiedSeatsAsync(int tripId);
        Task<Ticket> SellTicketAsync(int tripId, int seatNumber, Passenger passengerInfo, int? userId = null);
        Task CancelTicketAsync(string pnrCode, int? requestingUserId = null);
        Task<int> CleanupExpiredTicketsAsync();
    }
}