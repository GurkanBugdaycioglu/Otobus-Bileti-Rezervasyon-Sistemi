namespace OtobusBileti.Entities.Concrete
{
    public abstract class Vehicle : BaseEntity
    {
        private string _plateNumber = string.Empty;

        public string PlateNumber
        {
            get => _plateNumber;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Plaka bilgisi boş olamaz.");
                _plateNumber = value.Trim().ToUpperInvariant();
            }
        }

        public string BrandModel { get; set; } = string.Empty;
        public abstract int SeatCapacity { get; }
        public abstract decimal CalculateComfortMultiplier();
    }
}