using OtobusBileti.Entities.Enums;

namespace OtobusBileti.Entities.Concrete
{
    public class Bus : Vehicle
    {
        private int _seatCount;

        public SeatLayoutType LayoutType { get; set; }

        public int SeatCount
        {
            get => _seatCount;
            set
            {
                if (value < 20 || value > 60)
                    throw new ArgumentOutOfRangeException(nameof(SeatCount), "Otobüs koltuk sayısı 20 ile 60 arasında olmalıdır.");
                _seatCount = value;
            }
        }

        public override int SeatCapacity => SeatCount;
        public override decimal CalculateComfortMultiplier()
        {
            return LayoutType == SeatLayoutType.TwoPlusOne ? 1.15m : 1.00m;
        }

        public ICollection<Trip> Trips { get; set; } = new List<Trip>();
    }
}