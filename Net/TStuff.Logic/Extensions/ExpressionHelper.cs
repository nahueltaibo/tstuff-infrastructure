using System.Collections;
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
                var searchTermLower = searchTerm.ToLower(); // Convert search term to lowercase
                var searchTermWords = searchTermLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var quickSearchableProperties = typeof(T).GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(QuickSearchableAttribute)));

                var parameterExp = Expression.Parameter(typeof(T), "type");
                Expression? searchExp = null;

                foreach (var word in searchTermWords)
                {
                    var wordLower = word.ToLower(); // Convert each word to lowercase
                    foreach (var property in quickSearchableProperties)
                    {
                        var propertyExp = Expression.Property(parameterExp, property);
                        var toLowerMethod = typeof(string).GetMethod("ToLower", Type.EmptyTypes);
                        var toLowerExp = Expression.Call(propertyExp, toLowerMethod); // Convert property value to lowercase
                        var constantExp = Expression.Constant(wordLower);
                        var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                        var containsExp = Expression.Call(toLowerExp, containsMethod, constantExp); // Apply Contains on lowercase values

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
        //public static IQueryable<T> ApplySearchTerm<T>(this IQueryable<T> query, string? searchTerm)
        //{
        //    if (!string.IsNullOrWhiteSpace(searchTerm))
        //    {
        //        var searchTermWords = searchTerm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        //        var quickSearchableProperties = typeof(T).GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(QuickSearchableAttribute)));

        //        var parameterExp = Expression.Parameter(typeof(T), "type");
        //        Expression? searchExp = null;

        //        foreach (var word in searchTermWords)
        //        {
        //            foreach (var property in quickSearchableProperties)
        //            {
        //                var propertyExp = Expression.Property(parameterExp, property);
        //                var constantExp = Expression.Constant(word);
        //                var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
        //                var containsExp = Expression.Call(propertyExp, containsMethod, constantExp);

        //                searchExp = searchExp == null ? containsExp : Expression.Or(searchExp, containsExp);
        //            }
        //        }

        //        if (searchExp != null)
        //        {
        //            var lambdaExp = Expression.Lambda<Func<T, bool>>(searchExp, parameterExp);
        //            query = query.Where(lambdaExp);
        //        }
        //    }

        //    return query;
        //}

        public static IQueryable<T> ApplyFiltering<T>(this IQueryable<T> query, IEnumerable<Filter> filters)
        {
            var parameter = Expression.Parameter(typeof(T), "type");
            Expression? combinedFilter = null;

            foreach (var filter in filters)
            {
                try
                {
                    // Verify property exists before applying filter
                    var propertyInfo = typeof(T).GetProperty(filter.Property, 
                        BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                    
                    if (propertyInfo != null)
                    {
                        var filterExpression = BuildFilterExpression<T>(parameter, filter);
                        
                        // Combine filters with AND operation
                        combinedFilter = combinedFilter == null 
                            ? filterExpression 
                            : Expression.AndAlso(combinedFilter, filterExpression);
                    }
                }
                catch (Exception)
                {
                    // If any error occurs during filter application, skip this filter
                    continue;
                }
            }

            // Apply the combined filter if any
            if (combinedFilter != null)
            {
                var lambda = Expression.Lambda<Func<T, bool>>(combinedFilter, parameter);
                query = query.Where(lambda);
            }

            return query;
        }

        public static IQueryable<E> ApplySorting<E>(this IQueryable<E> query, IEnumerable<Sort> sorts)
        {
            bool isFirstSort = true;
            foreach (var sort in sorts)
            {
                if (sort.Direction == null || sort.Direction.ToLower() != "asc" && sort.Direction.ToLower() != "desc")
                {
                    throw new NotSupportedException($"Invalid sort order '{sort.Direction}'.");
                }
                var property = typeof(E).GetProperty(sort.Property, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (property == null)
                {
                    throw new NotSupportedException($"Invalid sort property '{sort.Property}'.");
                }

                query = ApplySortOrder(query, property, sort.Direction, isFirstSort);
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

        private static Expression BuildFilterExpression<T>(ParameterExpression parameter, Filter filter)
        {
            var propertyExp = Expression.Property(parameter, filter.Property);

            if (!string.IsNullOrEmpty(filter.Operation) && filter.Operation.ToLower() == "contains")
            {
                return BuildContainsExpression(propertyExp, filter.Value);
            }
            else if (filter.Operation == "in")
            {
                return BuildInExpression(propertyExp, filter.Value);
            }
            else
            {
                return BuildEqualityExpression(propertyExp, filter);
            }
        }

        private static Expression BuildContainsExpression(MemberExpression propertyExp, object? value)
        {
            if (propertyExp.Type != typeof(string))
                throw new ArgumentException("Contains operation is only supported for string properties");

            if (value is string stringValue)
            {
                var words = stringValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                Expression? result = null;

                foreach (var word in words)
                {
                    var constantExp = Expression.Constant(word.ToLower());
                    var toLowerMethod = typeof(string).GetMethod("ToLower", Type.EmptyTypes);
                    var propertyToLowerExp = Expression.Call(propertyExp, toLowerMethod);
                    var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                    var containsExp = Expression.Call(propertyToLowerExp, containsMethod, constantExp);

                    result = result == null ? containsExp : Expression.AndAlso(result, containsExp);
                }

                return result ?? Expression.Constant(true);
            }

            throw new ArgumentException("Invalid value for contains operation");
        }

        private static Expression BuildInExpression(MemberExpression propertyExp, object? value)
        {
            if (value is not IList filterList || filterList.Count == 0)
                throw new ArgumentException("Invalid value for in operation");

            Expression? result = null;
            foreach (var item in filterList)
            {
                var constantExp = Expression.Constant(Convert.ChangeType(item, propertyExp.Type));
                var equalExp = Expression.Equal(propertyExp, constantExp);
                result = result == null ? equalExp : Expression.OrElse(result, equalExp);
            }

            return result ?? Expression.Constant(false);
        }

        private static Expression BuildEqualityExpression(MemberExpression propertyExp, Filter filter)
        {
            var constantExp = Expression.Constant(Convert.ChangeType(filter.Value, propertyExp.Type));
            return filter.Operation?.ToLower() switch
            {
                "eq" => Expression.Equal(propertyExp, constantExp),
                "ne" => Expression.NotEqual(propertyExp, constantExp),
                _ => throw new NotSupportedException($"Operation '{filter.Operation}' is not supported")
            };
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
