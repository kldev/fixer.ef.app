namespace K.Fixer.Api.Common.Persistence;

internal static class Search
{
    /// <summary>
    /// ILIKE pattern matching <paramref name="term"/> anywhere, with the wildcards a user may type escaped;
    /// null when there is nothing to search for.
    /// </summary>
    public static string? ContainsPattern(string? term) =>
        string.IsNullOrWhiteSpace(term)
            ? null
            : $"%{term.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
}
