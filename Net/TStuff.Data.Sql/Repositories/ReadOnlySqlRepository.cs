using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;
using System.Reflection;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Sql.Repositories
{
    public class ReadOnlySqlRepository<E> : BaseSqlRepository, IReadOnlyRepository<E> where E : Entity
    {
        protected readonly ILogger<ReadOnlySqlRepository<E>> logger;

        public ReadOnlySqlRepository(DbContext context, ILogger<ReadOnlySqlRepository<E>> logger) : base(context)
        {
            this.logger = logger;
        }

        public virtual E? GetById(int id)
        {
            return _context.Set<E>().Find(id);
        }

        public virtual async Task<E?> GetByIdAsync(int id)
        {
            return await _context.Set<E>().FindAsync(id);
        }

        public virtual async Task<IEnumerable<E>> GetByIdsAsync(IList<int> ids)
        {
            return await _context
                .Set<E>()
                .Where(e => ids.Contains(e.Id))
                .ToListAsync();
        }


        public virtual IQueryable<E> GetAll()
        {
            return _context.Set<E>().AsQueryable();
        }

        public virtual async Task<QueryResponse<E>> GetAllAsync(RequestParams? queryParameters = null)
        {
            // Set default query parameters if not provided
            queryParameters ??= new RequestParams();

            // Get IQueryable of entities
            var query = _context.Set<E>().AsQueryable();

            // Apply filtering if provided
            if (queryParameters.Filter != null && queryParameters.Filter.Any())
            {
                query = ApplyFilter(query, queryParameters.Filter);
            }

            // Apply sorting if provided
            if (queryParameters.Sort != null && queryParameters.Sort.Any())
            {
                query = ApplySort(query, queryParameters.Sort);
            }

            // Get total count before pagination
            var totalCount = await query.CountAsync();

            // Apply pagination
            var pageSize = queryParameters.PageSize ?? RequestParams.DefaultPageSize;
            var pageNumber = queryParameters.Page ?? RequestParams.DefaultPage;
            var skipAmount = (pageNumber - 1) * pageSize;

            query = query.Skip(skipAmount).Take(pageSize);


            // Execute query to retrieve paginated data
            var data = await query.ToListAsync();

            // Construct and return QueryResponse
            var response = new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = pageNumber,
                    PageSize = pageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                }
            };

            return response;
        }

        private IQueryable<E> ApplyFilter(IQueryable<E> query, IList<Filter> filters)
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

            var convertedConstants = (constant.Value as string ?? "")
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

        private IQueryable<E> ApplySort(IQueryable<E> query, IList<Sort> sorts)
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
    }
}
