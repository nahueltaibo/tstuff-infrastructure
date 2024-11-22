using System.ComponentModel.DataAnnotations;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using ValidationException = TStuff.Model.Exceptions.ValidationException;

namespace TStuff.Logic.Services.Validation
{
    public class ValideOperation<E> : IValidateOperation<E> where E : Entity
    {
        public virtual async Task ValidateAsync(E entity)
        {
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(entity);

            if (!Validator.TryValidateObject(entity, validationContext, validationResults, validateAllProperties: true))
            {
                var errors = validationResults.ToDictionary(
                    r => r.MemberNames.FirstOrDefault() ?? "General",
                    r => r.ErrorMessage ?? "Invalid value"
                );

                throw new Model.Exceptions.ValidationException(typeof(E).Name, errors);
            }

            await Task.CompletedTask;
        }

        public virtual async Task ValidateRangeAsync(IEnumerable<E> entities)
        {
            var errors = new Dictionary<string, string>();
            var index = 0;

            foreach (var entity in entities)
            {
                try
                {
                    await ValidateAsync(entity);
                }
                catch (ValidationException ex)
                {
                    if (ex.ValidationErrors != null)
                    {
                        foreach (var error in ex.ValidationErrors)
                        {
                            errors.Add($"[{index}].{error.Key}", error.Value);
                        }
                    }
                }
                index++;
            }

            if (errors.Any())
            {
                throw new ValidationException(typeof(E).Name, errors);
            }
        }
    }
}