using OtobusBileti.Entities.Enums;

namespace OtobusBileti.Entities.Concrete
{
    public class User : BaseEntity
    {
        private string _email = string.Empty;
        private string _fullName = string.Empty;

        public string Email
        {
            get => _email;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !value.Contains('@'))
                    throw new ArgumentException("Geçerli bir e-posta adresi girilmelidir.");
                _email = value.Trim().ToLowerInvariant();
            }
        }

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ad soyad bilgisi boş bırakılamaz.");
                _fullName = value.Trim();
            }
        }

        public string PasswordHash { get; set; } = string.Empty;
        public string PasswordSalt { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Customer;
        public int? PassengerId { get; set; }
        public Passenger? Passenger { get; set; }

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}