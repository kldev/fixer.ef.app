using Microsoft.AspNetCore.Http.HttpResults;

namespace K.Fixer.Api.Common.Errors;

internal static class ApiProblem
{
    /// <summary>A refusal decided by a slice: ProblemDetails with the stable <c>code</c> clients can rely on.</summary>
    public static ProblemHttpResult Of(int statusCode, string code, string title) =>
        TypedResults.Problem(
            title: title,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = code }
        );
}
