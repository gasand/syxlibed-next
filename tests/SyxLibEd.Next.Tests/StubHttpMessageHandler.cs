using System.Net;
using System.Text;

namespace SyxLibEd.Next.Tests;

/// <summary>
/// Fake site for the tests: answers with the prepared responses, in order, and remembers the requests it received.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    public const string TestSiteAddress = "http://localhost:5175/";

    private readonly Queue<HttpResponseMessage> responses = new();

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>The body of every request, read at once because the content is disposed after sending.</summary>
    public List<string> RequestBodies { get; } = [];

    public HttpClient CreateHttpClient()
    {
        return new HttpClient(this) { BaseAddress = new Uri(TestSiteAddress) };
    }

    public void AddJsonResponse(HttpStatusCode statusCode, string json, string mediaType = "application/json")
    {
        responses.Enqueue(new HttpResponseMessage(statusCode) { Content = new StringContent(json, Encoding.UTF8, mediaType) });
    }

    public void AddResponse(HttpResponseMessage response)
    {
        responses.Enqueue(response);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        RequestBodies.Add(body);
        return responses.Dequeue();
    }
}
