namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserIdProvider
    {
        Task<string> GetCurrentUserIdAsync();
    }
}
