using ForEach.Conduit;

namespace MojaMesara.Api.Results;

/// <summary>Maps a <see cref="ValueResult{T}"/> to the HTTP result every route handler returns.</summary>
internal static class ValueResultHttpExtensions
{
    // ForEach.Conduit exposes error kinds only through its factories; read their codes once instead of
    // hard-coding strings the library may change.
    private static readonly string ValidationCode = Error.Validation(string.Empty).Code;
    private static readonly string NotFoundCode = Error.NotFound(string.Empty).Code;
    private static readonly string ConflictCode = Error.Conflict(string.Empty).Code;
    private static readonly string UnauthorizedCode = Error.Unauthorized(string.Empty).Code;

    internal static IResult ToHttpResult<T>(this ValueResult<T> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : ToProblem(result.Error ?? throw MissingError());

    internal static IResult ToHttpResult(this ValueResult result) =>
        result.IsSuccess ? TypedResults.NoContent() : ToProblem(result.Error ?? throw MissingError());

    private static InvalidOperationException MissingError() => new("A failed result carries no error.");

    private static IResult ToProblem(Error error)
    {
        if (error.InnerErrors is { Count: > 0 } inner)
        {
            var errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [error.Code] = [.. inner.Select(e => e.Message)],
            };
            return TypedResults.ValidationProblem(errors, title: error.Message);
        }

        var status = error.Code switch
        {
            var code when code == ValidationCode => StatusCodes.Status400BadRequest,
            var code when code == NotFoundCode => StatusCodes.Status404NotFound,
            var code when code == ConflictCode => StatusCodes.Status409Conflict,
            var code when code == UnauthorizedCode => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        return TypedResults.Problem(detail: error.Message, statusCode: status, title: error.Code);
    }
}
