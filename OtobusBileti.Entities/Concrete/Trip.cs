using System.Net.Sockets;

namespace OtobusBileti.Entities.Concrete
{
    public class Trip : BaseEntity
    {
        private decimal _basePrice;

        public string DepartureCity { get; set; } = string.Empty;
        public string ArrivalCity { get; set; } = string.Empty;
        public DateTime DepartureTime { get; set; }
        public DateTime EstimatedArrivalTime { get; set; }

        public decimal BasePrice
        {
            get => _basePrice;
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Sefer taban fiyatı 0'dan büyük olmalıdır.");
                _basePrice = value;
            }
        }

        public int BusId { get; set; }
        public Bus Bus { get; set; } = null!;

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

        public string RouteSummary => $"{DepartureCity} -> {ArrivalCity} ({DepartureTime:dd.MM.yyyy HH:mm})";
    }
}