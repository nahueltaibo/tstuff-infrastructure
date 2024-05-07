using Newtonsoft.Json;
using System.Linq.Expressions;
using System.Reflection;
using TStuff.Model.Attributes;
using TStuff.Model.Queries;

namespace TStuff.Logic.Extensions
{
    public static class QueriableExtensions
    {
        public static IQueryable<T> ApplySearchTerm<T>(this IQueryable<T> query, string? searchTerm)
        {
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var searchTermWords = searchTerm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var quickSearchableProperties = typeof(T).GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(QuickSearchableAttribute)));

                var parameterExp = Expression.Parameter(typeof(T), "type");
                Expression? searchExp = null;

                foreach (var word in searchTermWords)
                {
                    foreach (var property in quickSearchableProperties)
                    {
                        var propertyExp = Expression.Property(parameterExp, property);
                        var constantExp = Expression.Constant(word);
                        var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                        var containsExp = Expression.Call(propertyExp, containsMethod, constantExp);

                        searchExp = searchExp == null ? containsExp : Expression.Or(searchExp, containsExp);
                    }
                }

                if (searchExp != null)
                {
                    var lambdaExp = Expression.Lambda<Func<T, bool>>(searchExp, parameterExp);
                    query = query.Where(lambdaExp);
                }
            }

            return query;
        }

        public static IQueryable<T> ApplyFiltering<T>(this IQueryable<T> query, IEnumerable<Filter> filters)
        {
            foreach (var filter in filters)
            {
                query = ApplyFilter(query, filter);
            }

            return query;
        }

        public static IQueryable<E> ApplySorting<E>(this IQueryable<E> query, IEnumerable<Sort> sorts)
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

        public static IQueryable<T> ApplyPaging<T>(this IQueryable<T> query, int page, int pageSize)
        {
            var skip = (page - 1) * pageSize;
            query = query.Skip(skip).Take(pageSize);

            return query;
        }

        private static IQueryable<T> ApplyFilter<T>(IQueryable<T> query, Filter filter)
        {
            var parameterExp = Expression.Parameter(typeof(T), "type");
            var propertyExp = Expression.Property(parameterExp, filter.Property);

            if (!string.IsNullOrEmpty(filter.Operation) && filter.Operation.ToLower() == "contains")
            {
                query = ApplyContainsFilter(query, filter, propertyExp, parameterExp);
            }
            else
            {
                query = ApplyEqualityFilter(query, filter, propertyExp, parameterExp);
            }
            return query;
        }

        private static IQueryable<T> ApplyContainsFilter<T>(IQueryable<T> query, Filter filter, MemberExpression propertyExp, ParameterExpression parameterExp)
        {
            if (propertyExp.Type == typeof(int) || propertyExp.Type == typeof(double) || propertyExp.Type == typeof(decimal))
            {
                var numValues = JsonConvert.DeserializeObject<double[]>(filter.Value);
                query = ApplyNumericContainsFilter(query, numValues, propertyExp, parameterExp);
            }
            else if (propertyExp.Type == typeof(string))
            {
                var words = filter.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                query = ApplyStringContainsFilter(query, words, propertyExp, parameterExp);
            }

            return query;
        }

        private static IQueryable<T> ApplyNumericContainsFilter<T>(IQueryable<T> query, double[] numValues, MemberExpression propertyExp, ParameterExpression parameterExp)
        {
            Expression? operationExp = null;
            foreach (var numValue in numValues)
            {
                var constantExp = Expression.Constant(Convert.ChangeType(numValue, propertyExp.Type));
                var equalsExp = Expression.Equal(propertyExp, constantExp);
                operationExp = operationExp == null ? equalsExp : Expression.Or(operationExp, equalsExp);
            }

            if (operationExp != null)
            {
                var lambdaExp = Expression.Lambda<Func<T, bool>>(operationExp, parameterExp);
                query = query.Where(lambdaExp);
            }

            return query;
        }

        private static IQueryable<T> ApplyStringContainsFilter<T>(IQueryable<T> query, string[] words, MemberExpression propertyExp, ParameterExpression parameterExp)
        {
            Expression? operationExp = null;
            foreach (var word in words)
            {
                var constantExp = Expression.Constant(word);
                var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                var containsExp = Expression.Call(propertyExp, containsMethod, constantExp);
                operationExp = operationExp == null ? containsExp : Expression.Or(operationExp, containsExp);
            }

            if (operationExp != null)
            {
                var lambdaExp = Expression.Lambda<Func<T, bool>>(operationExp, parameterExp);
                query = query.Where(lambdaExp);
            }

            return query;
        }

        private static IQueryable<T> ApplyEqualityFilter<T>(IQueryable<T> query, Filter filter, MemberExpression propertyExp, ParameterExpression parameterExp)
        {
            var constantExp = Expression.Constant(Convert.ChangeType(filter.Value, propertyExp.Type));
            var operationExp = filter.Operation switch
            {
                "eq" => Expression.Equal(propertyExp, constantExp),
                "ne" => Expression.NotEqual(propertyExp, constantExp),
                _ => throw new NotSupportedException($"Operation '{filter.Operation}' is not supported")
            };

            var lambdaExp = Expression.Lambda<Func<T, bool>>(operationExp, parameterExp);
            return query.Where(lambdaExp);
        }

        private static IQueryable<E> ApplySortOrder<E>(IQueryable<E> query, PropertyInfo property, string order, bool isFirstSort)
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
    }
}
