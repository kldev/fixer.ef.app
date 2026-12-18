using System.Linq.Expressions;

namespace K.Fixer.Api.Common.Persistence;

internal static class Queries
{
    extension<T>(IQueryable<T> query)
    {
        /// <summary>An optional filter in a query chain: applied only when the caller gave a value.</summary>
        public IQueryable<T> WhereIf(bool given, Expression<Func<T, bool>> predicate) =>
            given ? query.Where(predicate) : query;
    }
}
