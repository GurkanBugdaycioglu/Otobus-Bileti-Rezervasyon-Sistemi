using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.Services.Interfaces
{
    public interface IAuthService
    {
        User? CurrentUser { get; }
        Task<User> RegisterCustomerAsync(string fullName, string email, string password);
        Task<User> LoginAsync(string email, string password);
        void Logout();
    }
}