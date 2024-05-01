using Microsoft.AspNetCore.Mvc;
using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface ICrudController<E> : IReadOnlyController<E> where E : Entity
    {
        Task<ActionResult<E>> CreateAsync(E entity);

        Task<ActionResult<E>> UpdateAsync(int id, E entity);

        Task<ActionResult> DeleteAsync(int id);
    }
}
