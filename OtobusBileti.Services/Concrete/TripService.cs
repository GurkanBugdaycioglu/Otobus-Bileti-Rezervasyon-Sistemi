using Microsoft.EntityFrameworkCore;
using OtobusBileti.DataAccess.Context;
using OtobusBileti.DataAccess.Interfaces;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.Services.Concrete
{
    public class TripService : ITripService
    {
        private readonly AppDbContext _context;
        private readonly IRepository<Trip> _tripRepository;

        public TripService(AppDbContext context, IRepository<Trip> tripRepository)
        {
            _context = context;
            _tripRepository = tripRepository;
        }

        public async Task<List<Trip>> GetAllTripsWithBusAsync()
        {
            return await _context.Trips
                .Include(t => t.Bus)
                .Where(t => t.IsActive)
                .OrderBy(t => t.DepartureTime)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Trip>> SearchTripsAsync(string departureCity, string arrivalCity, DateTime date)
        {
            var targetDate = date.Date;
            return await _context.Trips
                .Include(t => t.Bus)
                .Include(t => t.Tickets)
                .Where(t => t.IsActive
                         && t.DepartureCity.ToLower() == departureCity.Trim().ToLower()
                         && t.ArrivalCity.ToLower() == arrivalCity.Trim().ToLower()
                         && t.DepartureTime.Date == targetDate)
                .OrderBy(t => t.DepartureTime)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Trip?> GetTripWithDetailsAsync(int tripId)
        {
            return await _context.Trips
                .Include(t => t.Bus)
                .Include(t => t.Tickets.Where(tk => tk.IsActive))
                .ThenInclude(tk => tk.Passenger)
                .FirstOrDefaultAsync(t => t.Id == tripId && t.IsActive);
        }

        public async Task AddTripAsync(Trip trip)
        {
            if (trip.DepartureCity.Equals(trip.ArrivalCity, StringComparison.OrdinalIgnoreCase))
                throw new BusinessRuleException("Kalkış ve varış şehirleri aynı olamaz.");

            if (trip.EstimatedArrivalTime <= trip.DepartureTime)
                throw new BusinessRuleException("Tahmini varış zamanı kalkış zamanından sonra olmalıdır.");

            bool hasScheduleConflict = await _tripRepository.AnyAsync(t =>
                t.BusId == trip.BusId &&
                trip.DepartureTime < t.EstimatedArrivalTime &&
                trip.EstimatedArrivalTime > t.DepartureTime);

            if (hasScheduleConflict)
                throw new BusinessRuleException("Seçilen otobüsün belirtilen zaman aralığında başka bir seferi bulunuyor.");

            await _tripRepository.AddAsync(trip);
        }

        public async Task DeleteTripAsync(int tripId)
        {
            var trip = await _context.Trips
                .Include(t => t.Tickets)
                .FirstOrDefaultAsync(t => t.Id == tripId)
                ?? throw new BusinessRuleException("Silinecek sefer bulunamadı.");

            if (trip.Tickets.Count > 0)
            {
                _context.Tickets.RemoveRange(trip.Tickets);
            }

            _context.Trips.Remove(trip);
            await _context.SaveChangesAsync();
        }

        public async Task<decimal> CalculateTicketPriceAsync(int tripId)
        {
            var trip = await _context.Trips
                .Include(t => t.Bus)
                .FirstOrDefaultAsync(t => t.Id == tripId && t.IsActive)
                ?? throw new BusinessRuleException("Sefer bilgisi bulunamadı.");

            return Math.Round(trip.BasePrice * trip.Bus.CalculateComfortMultiplier(), 2);
        }
    }
}