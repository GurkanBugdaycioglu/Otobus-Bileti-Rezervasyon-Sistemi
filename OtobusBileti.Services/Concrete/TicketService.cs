using Microsoft.EntityFrameworkCore;
using OtobusBileti.DataAccess.Context;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.Services.Concrete
{
    public class TicketService : ITicketService
    {
        private readonly AppDbContext _context;
        private readonly ITripService _tripService;

        public TicketService(AppDbContext context, ITripService tripService)
        {
            _context = context;
            _tripService = tripService;
        }

        public async Task<List<Ticket>> GetTicketsByUserAsync(int userId)
        {
            return await _context.Tickets
                .Include(t => t.Passenger)
                .Include(t => t.Trip)
                .ThenInclude(tr => tr.Bus)
                .Where(t => t.IsActive && t.UserId == userId)
                .OrderByDescending(t => t.CreatedDate)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetTicketsByTripAsync(int tripId)
        {
            return await _context.Tickets
                .Include(t => t.Passenger)
                .Where(t => t.TripId == tripId && t.IsActive && t.Status != TicketStatus.Cancelled)
                .OrderBy(t => t.SeatNumber)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetAllTicketsWithDetailsAsync()
        {
            return await _context.Tickets
                .Include(t => t.Passenger)
                .Include(t => t.Trip)
                .ThenInclude(tr => tr.Bus)
                .Where(t => t.IsActive)
                .OrderByDescending(t => t.CreatedDate)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<int>> GetOccupiedSeatsAsync(int tripId)
        {
            return await _context.Tickets
                .Where(t => t.TripId == tripId && t.IsActive && t.Status != TicketStatus.Cancelled)
                .Select(t => t.SeatNumber)
                .ToListAsync();
        }

        public async Task<Ticket> SellTicketAsync(int tripId, int seatNumber, Passenger passengerInfo, int? userId = null)
        {
            var trip = await _context.Trips
                .Include(t => t.Bus)
                .FirstOrDefaultAsync(t => t.Id == tripId && t.IsActive)
                ?? throw new BusinessRuleException("Sefer bulunamadı.");

            if (trip.DepartureTime <= DateTime.Now)
                throw new BusinessRuleException("Kalkış saati geçmiş bir sefere bilet satılamaz.");

            if (seatNumber < 1 || seatNumber > trip.Bus.SeatCapacity)
                throw new BusinessRuleException($"Geçersiz koltuk numarası. Bu otobüste 1-{trip.Bus.SeatCapacity} arası koltuk seçebilirsiniz.");

            bool isSeatTaken = await _context.Tickets.AnyAsync(t =>
                t.TripId == tripId &&
                t.SeatNumber == seatNumber &&
                t.IsActive &&
                t.Status != TicketStatus.Cancelled);

            if (isSeatTaken)
                throw new BusinessRuleException($"{seatNumber} numaralı koltuk zaten dolu.");

            var passenger = await _context.Passengers
                .FirstOrDefaultAsync(p => p.NationalId == passengerInfo.NationalId);

            if (passenger == null)
            {
                passenger = passengerInfo;
                await _context.Passengers.AddAsync(passenger);
            }
            else
            {
                passenger.FirstName = passengerInfo.FirstName;
                passenger.LastName = passengerInfo.LastName;
                passenger.PhoneNumber = passengerInfo.PhoneNumber;
                passenger.Gender = passengerInfo.Gender;
                passenger.IsActive = true;
            }

            decimal finalPrice = await _tripService.CalculateTicketPriceAsync(tripId);
            string pnrCode = await GenerateUniquePnrAsync();

            var ticket = new Ticket
            {
                TripId = tripId,
                Passenger = passenger,
                SeatNumber = seatNumber,
                FinalPrice = finalPrice,
                PnrCode = pnrCode,
                UserId = userId,
                Status = TicketStatus.Sold
            };

            await _context.Tickets.AddAsync(ticket);
            await _context.SaveChangesAsync();

            return ticket;
        }

        public async Task CancelTicketAsync(string pnrCode, int? requestingUserId = null)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Trip)
                .FirstOrDefaultAsync(t => t.PnrCode == pnrCode.Trim().ToUpperInvariant() && t.IsActive)
                ?? throw new BusinessRuleException("Girilen PNR koduna ait aktif bilet bulunamadı.");

            if (ticket.Status == TicketStatus.Cancelled)
                throw new BusinessRuleException("Bu bilet zaten iptal edilmiş.");

            if (ticket.Trip.DepartureTime <= DateTime.Now)
                throw new BusinessRuleException("Sefer kalkış saati geçtiği için bilet iptal edilemez.");

            if (requestingUserId.HasValue && ticket.UserId != requestingUserId.Value)
                throw new BusinessRuleException("Yalnızca kendi hesabınıza ait biletleri iptal edebilirsiniz.");

            ticket.Status = TicketStatus.Cancelled;
            await _context.SaveChangesAsync();
        }

        public async Task<int> CleanupExpiredTicketsAsync()
        {
            var cutoffTime = DateTime.Now.AddHours(-24);

            return await _context.Tickets
                .Where(tk => tk.Trip.EstimatedArrivalTime <= cutoffTime)
                .ExecuteDeleteAsync();
        }

        private async Task<string> GenerateUniquePnrAsync()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            string pnr;
            do
            {
                pnr = new string(Enumerable.Range(0, 8)
                    .Select(_ => chars[Random.Shared.Next(chars.Length)])
                    .ToArray());
            } while (await _context.Tickets.AnyAsync(t => t.PnrCode == pnr));

            return pnr;
        }
    }
}