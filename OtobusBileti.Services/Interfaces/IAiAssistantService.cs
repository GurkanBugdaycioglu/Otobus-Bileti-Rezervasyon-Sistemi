namespace OtobusBileti.Services.Interfaces
{
    public interface IAiAssistantService
    {
        Task<string> AskAsync(string userQuestion, CancellationToken cancellationToken = default);
    }
}