using OtobusBileti.Entities.Concrete;

namespace OtobusBileti.Services.Interfaces
{
    public interface IBusService
    {
        Task<List<Bus>> GetAllBusesAsync();
        Task<Bus?> GetBusByIdAsync(int id);
        Task AddBusAsync(Bus bus);
        Task UpdateBusAsync(Bus bus);
        Task DeleteBusAsync(int id);
    }
}