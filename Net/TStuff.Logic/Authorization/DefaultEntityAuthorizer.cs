using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

public class DefaultEntityAuthorizer<E> : IEntityAuthorizer<E> where E : Entity
{
    public Task EnsureCanCreateAsync(string userId, E entity) => Task.CompletedTask;
    public Task EnsureCanReadAsync(string userId, E entity) => Task.CompletedTask;
    public Task EnsureCanUpdateAsync(string userId, E entity) => Task.CompletedTask;
    public Task EnsureCanDeleteAsync(string userId, E entity) => Task.CompletedTask;

    public QueryParameters RestrictToUserAccess(string userId, QueryParameters parameters)
    {
        return parameters; // No restrictions
    }
}