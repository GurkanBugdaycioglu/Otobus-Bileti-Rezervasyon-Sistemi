using System.Security.Cryptography;
using OtobusBileti.DataAccess.Interfaces;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.Services.Concrete
{
    public class AuthService : IAuthService
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100_000;

        private readonly IRepository<User> _userRepository;

        public User? CurrentUser { get; private set; }

        public AuthService(IRepository<User> userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<User> RegisterCustomerAsync(string fullName, string email, string password)
        {
            ValidatePassword(password);

            string normalizedEmail = email.Trim().ToLowerInvariant();
            bool emailExists = await _userRepository.AnyAsync(u => u.Email == normalizedEmail);
            if (emailExists)
                throw new BusinessRuleException("Bu e-posta adresiyle kayıtlı bir hesap zaten bulunuyor.");

            var (hash, salt) = CreatePasswordHash(password);

            var user = new User
            {
                FullName = fullName,
                Email = normalizedEmail,
                PasswordHash = hash,
                PasswordSalt = salt,
                Role = UserRole.Customer
            };

            await _userRepository.AddAsync(user);
            return user;
        }

        public async Task<User> LoginAsync(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new BusinessRuleException("E-posta ve şifre alanları boş bırakılamaz.");

            string normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await _userRepository.GetAsync(u => u.Email == normalizedEmail)
                ?? throw new BusinessRuleException("E-posta veya şifre hatalı.");

            if (!VerifyPasswordHash(password, user.PasswordHash, user.PasswordSalt))
                throw new BusinessRuleException("E-posta veya şifre hatalı.");

            CurrentUser = user;
            return user;
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        public static (string Hash, string Salt) CreatePasswordHash(string password)
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
        }

        private static bool VerifyPasswordHash(string password, string storedHash, string storedSalt)
        {
            byte[] saltBytes = Convert.FromBase64String(storedSalt);
            byte[] expectedHash = Convert.FromBase64String(storedHash);
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                throw new BusinessRuleException("Şifre en az 6 karakter olmalıdır.");
        }
    }
}