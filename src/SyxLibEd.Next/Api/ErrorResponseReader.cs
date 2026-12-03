using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SyxLibEd.Next.Api;

/// <summary>
/// Turns an error response from the site into a message the user can understand.
/// </summary>
public static class ErrorResponseReader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string message = await ReadProblemDetailsMessageAsync(response, cancellationToken)
            ?? $"The site answered {(int)response.StatusCode} {response.ReasonPhrase}.";
        return AddRetryAfter(message, response);
    }

    /// <summary>
    /// Not every error response is a Problem Details document (for example those of a proxy
    /// in front of the site): in that case we fall back on the HTTP status code.
    /// </summary>
    private static async Task<string?> ReadProblemDetailsMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            ProblemDetailsResponse? problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions, cancellationToken);
            return problem?.Detail ?? problem?.Title;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            // The response uses a charset .NET cannot decode: there is no detail to read.
            return null;
        }
    }

    private static string AddRetryAfter(string message, HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.TooManyRequests)
        {
            return message;
        }

        TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;
        return retryAfter is null ? message : $"{message} Try again in {(int)retryAfter.Value.TotalSeconds} seconds.";
    }
}
