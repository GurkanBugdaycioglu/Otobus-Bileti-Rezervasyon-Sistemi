using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.Services.Interfaces
{
    public interface ITicketService
    {
        Task<List<Ticket>> GetTicketsByTripAsync(int tripId);
        Task<List<Ticket>> GetAllTicketsWithDetailsAsync();
        Task<List<int>> GetOccupiedSeatsAsync(int tripId);
        Task<Ticket> SellTicketAsync(int tripId, int seatNumber, Passenger passengerInfo);
        Task CancelTicketAsync(string pnrCode);
    }
}