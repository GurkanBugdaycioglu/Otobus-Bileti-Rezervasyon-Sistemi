using OtobusBileti.Entities.Enums;

namespace OtobusBileti.Entities.Concrete
{
    public class Ticket : BaseEntity
    {
        public string PnrCode { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public decimal FinalPrice { get; set; }
        public TicketStatus Status { get; set; } = TicketStatus.Sold;
        public int TripId { get; set; }
        public Trip Trip { get; set; } = null!;

        public int PassengerId { get; set; }
        public Passenger Passenger { get; set; } = null!;
        public int? UserId { get; set; }
        public User? User { get; set; }
    }
}