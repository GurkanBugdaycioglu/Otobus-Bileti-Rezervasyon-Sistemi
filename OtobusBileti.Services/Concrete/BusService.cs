using OtobusBileti.DataAccess.Interfaces;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.Services.Concrete
{
    public class BusService : IBusService
    {
        private readonly IRepository<Bus> _busRepository;

        public BusService(IRepository<Bus> busRepository)
        {
            _busRepository = busRepository;
        }

        public async Task<List<Bus>> GetAllBusesAsync()
        {
            return await _busRepository.GetAllAsync();
        }

        public async Task<Bus?> GetBusByIdAsync(int id)
        {
            return await _busRepository.GetByIdAsync(id);
        }

        public async Task AddBusAsync(Bus bus)
        {
            bool plateExists = await _busRepository.AnyAsync(b => b.PlateNumber == bus.PlateNumber);
            if (plateExists)
                throw new BusinessRuleException($"{bus.PlateNumber} plakalı otobüs sistemde zaten kayıtlı.");

            await _busRepository.AddAsync(bus);
        }

        public async Task UpdateBusAsync(Bus bus)
        {
            bool duplicatePlate = await _busRepository.AnyAsync(b => b.PlateNumber == bus.PlateNumber && b.Id != bus.Id);
            if (duplicatePlate)
                throw new BusinessRuleException($"{bus.PlateNumber} plakası başka bir otobüse ait.");

            await _busRepository.UpdateAsync(bus);
        }

        public async Task DeleteBusAsync(int id)
        {
            var bus = await _busRepository.GetByIdAsync(id)
                ?? throw new BusinessRuleException("Silinecek otobüs bulunamadı.");

            await _busRepository.DeleteAsync(bus);
        }
    }
}