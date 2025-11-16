using Microsoft.AspNetCore.Mvc;
using TStuff.Domain.Entities;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface ICrudController<E> : IReadOnlyController<E> where E : Entity
    {
        Task<ActionResult<E>> CreateAsync(E entity);

        Task<ActionResult<E>> UpdateAsync(string id, E entity);

        Task<ActionResult> DeleteAsync(string id);
    }
}
