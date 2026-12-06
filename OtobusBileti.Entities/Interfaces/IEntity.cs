namespace OtobusBileti.Entities.Interfaces
{
    public interface IEntity
    {
        int Id { get; set; }
        DateTime CreatedDate { get; set; }
        bool IsActive { get; set; }
    }
}