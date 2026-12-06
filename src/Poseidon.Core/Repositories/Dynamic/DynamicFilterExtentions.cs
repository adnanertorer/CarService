using System.Linq.Dynamic.Core;
using System.Text;

namespace Poseidon.Core.Repositories.Dynamic;

internal static class IQueryableDynamicFilterExtentions
{
    private static readonly string[] _orders = { "asc", "desc" };
    private static readonly string[] _logics = { "and", "or" };

    private static readonly IDictionary<string, string> _operators = new Dictionary<string, string>
    {
        { "eq", "=" },
        { "neq", "!=" },
        { "lt", "<" },
        { "lte", "<=" },
        { "gt", ">" },
        { "gte", ">=" },
        { "isnull", "== null" },
        { "isnotnull", "!= null" },
        { "startswith", "StartsWith" },
        { "endswith", "EndsWith" },
        { "contains", "Contains" },
        { "doesnotcontain", "Contains" }
    };

    public static IQueryable<T> ToDynamic<T>(this IQueryable<T> query, DynamicQuery dynamicQuery)
    {
        if (dynamicQuery.Filter is not null)
            query = Filter(query, dynamicQuery.Filter);
        if (dynamicQuery.Sort is not null && dynamicQuery.Sort.Any())
            query = Sort(query, dynamicQuery.Sort);
        return query;
    }

    private static IQueryable<T> Filter<T>(IQueryable<T> queryable, Filter filter)
    {
        if (filter is null)
            return queryable;

        var filters = GetAllFilters(filter);

        if (!filters.Any())
            return queryable;

        var values = filters.Select(f => f.Value).ToArray();
        var where = Transform(filter, filters);

        if (!string.IsNullOrWhiteSpace(where) && values != null && values.Any())
            queryable = queryable.Where(where, values);

        return queryable;
    }

    private static IQueryable<T> Sort<T>(IQueryable<T> queryable, IEnumerable<Sort> sort)
    {
        if (sort == null || !sort.Any())
            return queryable;

        var orderedQuery = queryable;
        bool firstSort = true;

        foreach (var item in sort)
        {
            if (string.IsNullOrWhiteSpace(item.Field))
                throw new ArgumentException("Invalid Field");

            if (string.IsNullOrWhiteSpace(item.Dir) || !_orders.Contains(item.Dir.ToLower()))
                throw new ArgumentException("Invalid Order Type");

            string ordering = $"{item.Field} {item.Dir}";

            if (firstSort)
            {
                orderedQuery = orderedQuery.OrderBy(ordering);
                firstSort = false;
            }
            else
            {
                orderedQuery = ((IOrderedQueryable<T>)orderedQuery).ThenBy(ordering);
            }
        }

        return orderedQuery;
    }

    public static IList<Filter> GetAllFilters(Filter filter)
    {
        List<Filter> filters = new();
        GetFilters(filter, filters);
        return filters;
    }

    private static void GetFilters(Filter filter, IList<Filter> filters)
    {
        filters.Add(filter);
        if (filter.Filters is not null && filter.Filters.Any())
            foreach (Filter item in filter.Filters)
                GetFilters(item, filters);
    }

    public static string Transform(Filter filter, IList<Filter> filters)
    {
        if (string.IsNullOrEmpty(filter.Field))
            throw new ArgumentException("Invalid Field");
        if (string.IsNullOrEmpty(filter.Operator) || !_operators.ContainsKey(filter.Operator))
            throw new ArgumentException("Invalid Operator");

        var index = filters.IndexOf(filter);
        var comparison = _operators[filter.Operator];
        StringBuilder where = new();

        if (!string.IsNullOrWhiteSpace(filter.Value))
        {
            if (filter.Operator == "doesnotcontain")
                where.Append($"(!np({filter.Field}).{comparison}(@{index.ToString()}))");
            else if (comparison is "StartsWith" or "EndsWith" or "Contains")
                where.Append($"(np({filter.Field}).{comparison}(@{index.ToString()}))");
            else
                where.Append($"np({filter.Field}) {comparison} @{index.ToString()}");
        }
        else if (filter.Operator is "isnull" or "isnotnull")
        {
            where.Append($"np({filter.Field}) {comparison}");
        }

        if (filter.Logic is not null && filter.Filters is not null && filter.Filters.Any())
        {
            if (!_logics.Contains(filter.Logic))
                throw new ArgumentException("Invalid Logic");
            return
                $"{where} {filter.Logic} ({string.Join(separator: $" {filter.Logic} ", value: filter.Filters.Select(f => Transform(f, filters)).ToArray())})";
        }

        return where.ToString();
    }
}
