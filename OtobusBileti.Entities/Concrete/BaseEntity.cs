using OtobusBileti.Entities.Interfaces;

namespace OtobusBileti.Entities.Concrete
{
    public abstract class BaseEntity : IEntity
    {
        public int Id { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
    }
}