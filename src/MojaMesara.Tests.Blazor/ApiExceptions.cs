using System.Net;
using System.Text;
using Refit;

namespace MojaMesara.Tests.Blazor;

/// <summary>Builds the Refit exceptions the API's Problem Details responses produce.</summary>
internal static class ApiExceptions
{
    internal static async Task<ApiException> ProblemAsync(HttpStatusCode status, string detail)
    {
        var json = $$"""{"title":"Error","status":{{(int)status}},"detail":"{{detail}}"}""";
        return await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Post, new Uri("http://localhost/v1/account")),
            HttpMethod.Post,
            new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") },
            new RefitSettings());
    }
}
