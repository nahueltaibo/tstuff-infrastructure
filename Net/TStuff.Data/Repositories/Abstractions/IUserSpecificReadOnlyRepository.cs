using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    /// <summary>
    /// Handles reading of user specific entities. Every request is automatically filtered by the current user.
    /// </summary>
    /// <typeparam name="UE"></typeparam>
    public interface IUserSpecificReadOnlyRepository<UE> : IReadOnlyRepository<UE> where UE : UserEntity
    {
    }
}
