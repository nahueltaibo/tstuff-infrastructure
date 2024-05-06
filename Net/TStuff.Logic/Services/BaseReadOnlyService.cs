using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public abstract class BaseReadOnlyService<E> where E : Entity
    {
        protected IQueryable<E> ApplyFilter(IQueryable<E> query, IEnumerable<Filter> filters)
        {
            foreach (var filter in filters)
            {
                var property = typeof(E).GetProperty(filter.Property, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                if (property == null)
                {
                    throw new NotSupportedException($"Invalid property '{filter.Property}' specified in filter.");
                }

                query = query.Where(GetFilterExpression(property, filter));
            }

            return query;
        }

        protected IQueryable<E> ApplySort(IQueryable<E> query, IEnumerable<Sort> sorts)
        {
            bool isFirstSort = true;
            foreach (var sort in sorts)
            {
                if (sort.Order == null || sort.Order.ToLower() != "asc" && sort.Order.ToLower() != "desc")
                {
                    throw new NotSupportedException($"Invalid sort order '{sort.Order}'.");
                }
                var property = typeof(E).GetProperty(sort.Property, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (property == null)
                {
                    throw new NotSupportedException($"Invalid sort property '{sort.Property}'.");
                }

                query = ApplySortOrder(query, property, sort.Order, isFirstSort);
                isFirstSort = false;
            }

            return query;
        }

        private IQueryable<E> ApplySortOrder(IQueryable<E> query, PropertyInfo property, string order, bool isFirstSort)
        {
            var parameter = Expression.Parameter(typeof(E), "e");
            var propertyAccess = Expression.MakeMemberAccess(parameter, property);
            var orderByExp = Expression.Lambda(propertyAccess, parameter);

            string methodName;
            if (isFirstSort)
            {
                methodName = order?.ToLower() == "desc" ? "OrderByDescending" : "OrderBy";
            }
            else
            {
                methodName = order?.ToLower() == "desc" ? "ThenByDescending" : "ThenBy";
            }

            var orderByMethod = typeof(Queryable).GetMethods().Single(
                    method => method.Name == methodName &&
                              method.IsGenericMethodDefinition &&
                              method.GetGenericArguments().Length == 2 &&
                              method.GetParameters().Length == 2)
                          .MakeGenericMethod(typeof(E), property.PropertyType);

            return (IQueryable<E>)orderByMethod.Invoke(null, new object[] { query, orderByExp });
        }

        protected IList<Filter> DeserializeFilters(string? filterString)
        {
            var filter = new List<Filter>();
            if (filterString != null)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } // Optional: convert enum strings to camelCase
                    };
                    filter.AddRange(JsonSerializer.Deserialize<List<Filter>>(filterString, options));
                }
                catch (Exception)
                {
                    // Invalid filter, just ignore it
                }
            }
            return filter;
        }

        protected IEnumerable<Sort> DeserializeSort(string? sortString)
        {
            var sort = new List<Sort>();
            if (sortString != null)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } // Optional: convert enum strings to camelCase
                    };
                    sort.AddRange(JsonSerializer.Deserialize<List<Sort>>(sortString, options));
                }
                catch (Exception)
                {
                    // Invalid filter, just ignore it
                }
            }
            return sort;
        }

        private Expression<Func<E, bool>> GetFilterExpression(PropertyInfo property, Filter filter)
        {
            var parameter = Expression.Parameter(typeof(E), "e");
            var memberAccess = Expression.MakeMemberAccess(parameter, property);
            var constant = Expression.Constant(filter.Value);
            var body = GetComparisonExpression(memberAccess, constant, filter.Operation);
            return Expression.Lambda<Func<E, bool>>(body, parameter);
        }

        private Expression GetComparisonExpression(MemberExpression memberAccess, ConstantExpression constant, string operation)
        {
            switch (operation?.ToLower())
            {
                case "eq": // Equal (case-insensitive)
                    return Expression.Equal(
                        Expression.Call(memberAccess, typeof(string).GetMethod("ToLower", Type.EmptyTypes)),
                        Expression.Call(constant, typeof(string).GetMethod("ToLower", Type.EmptyTypes))
                    );
                case "neq": // Not equal (case-insensitive)
                    return Expression.NotEqual(
                        Expression.Call(memberAccess, typeof(string).GetMethod("ToLower", Type.EmptyTypes)),
                        Expression.Call(constant, typeof(string).GetMethod("ToLower", Type.EmptyTypes))
                    );
                case "contains": // Contains
                    if (memberAccess.Type == typeof(string))
                    {
                        return GenerateContainsStringComparisonExpression(memberAccess, constant);
                    }
                    if (memberAccess.Type == typeof(int) || memberAccess.Type == typeof(long))
                    {
                        return GenerateContainsIntComparisonExpression(memberAccess, constant);
                    }

                    throw new NotSupportedException($"Operation 'contains' is not supported for properties of type {memberAccess.Type}.");

                // Add more cases for other operations as needed
                default:
                    throw new NotSupportedException($"Operation '{operation}' is not supported.");
            }
        }

        private static Expression GenerateContainsIntComparisonExpression(MemberExpression memberAccess, ConstantExpression constant)
        {
            // Convert the constant value to the type of the member property
            var targetType = memberAccess.Type;

            // Value will be a list of int like [1,2,3] so we remove the [] and split by comma
            var convertedConstants = (constant.Value as string ?? "")
                .Replace("[", "")
                .Replace("]", "")
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => (int)Convert.ChangeType(value.Trim(), targetType))
                .ToArray();

            // Create an expression to check if the member property value is contained in the list of constant values
            var containsMethod = typeof(Enumerable).GetMethods()
                .First(method => method.Name == "Contains" && method.GetParameters().Length == 2)
                .MakeGenericMethod(targetType);

            var constantArray = Expression.Constant(convertedConstants, typeof(IEnumerable<>).MakeGenericType(targetType));
            var containsCall = Expression.Call(containsMethod, constantArray, memberAccess);

            return containsCall;
        }

        private static Expression GenerateContainsStringComparisonExpression(MemberExpression memberAccess, ConstantExpression constant)
        {
            var words = (constant.Value as string ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Expression expression = null;
            foreach (var word in words)
            {
                var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                var wordExpression = Expression.Constant(word.ToLower());
                var wordContainsExpression = Expression.Call(
                    Expression.Call(memberAccess, typeof(string).GetMethod("ToLower", Type.EmptyTypes)),
                    containsMethod,
                    wordExpression
                );
                expression = expression == null ? wordContainsExpression : Expression.AndAlso(expression, wordContainsExpression);
            }
            return expression;
        }
    }
}
