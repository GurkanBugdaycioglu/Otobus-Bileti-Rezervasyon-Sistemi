using System.Net.Sockets;

namespace OtobusBileti.Entities.Concrete
{
    public class Passenger : BaseEntity
    {
        private string _nationalId = string.Empty;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;

        public string NationalId
        {
            get => _nationalId;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length != 11 || !value.All(char.IsDigit))
                    throw new ArgumentException("T.C. Kimlik Numarası 11 haneli rakamlardan oluşmalıdır.");
                _nationalId = value;
            }
        }

        public string FirstName
        {
            get => _firstName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Yolcu adı boş bırakılamaz.");
                _firstName = value.Trim();
            }
        }

        public string LastName
        {
            get => _lastName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Yolcu soyadı boş bırakılamaz.");
                _lastName = value.Trim().ToUpperInvariant();
            }
        }

        public string FullName => $"{FirstName} {LastName}";
        public string PhoneNumber { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}