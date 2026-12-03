using System.Net;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;

namespace SyxLibEd.Next.Tests.Api;

public class SysexDbApiClientTests
{
    private const string ClientId = "test-client";

    private const string OneSysexPage = """
        {"items":[{"id":7,"url":"x","device":{"id":5,"name":"DX7","manufacturer":"Yamaha"},
        "type":{"id":1,"name":"Patch"},"description":"Brass","descriptionLicense":null,
        "uploadedOn":"2024-01-02T03:04:05Z","uploadedBy":null,"status":"uploaded","downloadCount":12,"isPrivate":false}],
        "page":1,"pageSize":100,"totalCount":1}
        """;

    private readonly StubHttpMessageHandler site = new();

    [Fact]
    public async Task WithoutSignIn_CallsCarryTheClientIdHeader()
    {
        site.AddJsonResponse(HttpStatusCode.OK, """{"items":[{"id":5,"name":"DX7","manufacturer":{"id":2,"name":"Yamaha"},"type":null,"family":null,"year":null,"url":"x","publicSysexCount":3}],"page":1,"pageSize":100,"totalCount":1}""");

        PageResponse<DeviceResponse> page = await CreateApiClient().SearchDevicesAsync("yamaha dx7", CancellationToken.None);

        HttpRequestMessage request = Assert.Single(site.Requests);
        Assert.Equal("http://localhost:5175/api/v1/devices?q=yamaha%20dx7&page=1&pageSize=100", request.RequestUri?.AbsoluteUri);
        Assert.Equal(ClientId, Assert.Single(request.Headers.GetValues("SysexDB-Client-Id")));
        Assert.Null(request.Headers.Authorization);
        DeviceResponse device = Assert.Single(page.Items);
        Assert.Equal("Yamaha", device.Manufacturer.Name);
        Assert.Equal(3, device.PublicSysexCount);
    }

    [Fact]
    public async Task MergedDevice_RedirectIsFollowedKeepingTheHeader()
    {
        var redirect = new HttpResponseMessage(HttpStatusCode.MovedPermanently);
        redirect.Headers.Location = new Uri("/api/v1/devices/9/sysex?page=1&pageSize=100", UriKind.Relative);
        site.AddResponse(redirect);
        site.AddJsonResponse(HttpStatusCode.OK, OneSysexPage);

        PageResponse<SysexMessageResponse> page = await CreateApiClient().GetDeviceSysexAsync(5, CancellationToken.None);

        Assert.Equal(2, site.Requests.Count);
        Assert.Equal("http://localhost:5175/api/v1/devices/9/sysex?page=1&pageSize=100", site.Requests[1].RequestUri?.ToString());
        Assert.True(site.Requests[1].Headers.Contains("SysexDB-Client-Id"));
        SysexMessageResponse sysexMessage = Assert.Single(page.Items);
        Assert.Equal("Patch", sysexMessage.Type?.Name);
        Assert.Equal(12, sysexMessage.DownloadCount);
    }

    [Fact]
    public async Task ProblemDetails_BecomeAnExceptionWithTheDetail()
    {
        site.AddJsonResponse(HttpStatusCode.NotFound, """{"title":"Not Found","status":404,"detail":"Device 99 does not exist."}""", "application/problem+json");

        var exception = await Assert.ThrowsAsync<SysexDbApiException>(() => CreateApiClient().GetDeviceSysexAsync(99, CancellationToken.None));

        Assert.Equal("Device 99 does not exist.", exception.Message);
    }

    [Fact]
    public async Task TooManyRequests_TellsWhenToTryAgain()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent("""{"detail":"Too many downloads."}"""),
        };
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        site.AddResponse(response);

        var exception = await Assert.ThrowsAsync<SysexDbApiException>(() => CreateApiClient().SearchDevicesAsync("dx7", CancellationToken.None));

        Assert.Equal("Too many downloads. Try again in 30 seconds.", exception.Message);
    }

    [Fact]
    public async Task ErrorWithoutProblemDetails_ShowsTheStatusCode()
    {
        site.AddJsonResponse(HttpStatusCode.BadGateway, "<html>Bad gateway</html>", "text/html");

        var exception = await Assert.ThrowsAsync<SysexDbApiException>(() => CreateApiClient().SearchDevicesAsync("dx7", CancellationToken.None));

        Assert.Equal("The site answered 502 Bad Gateway.", exception.Message);
    }

    private SysexDbApiClient CreateApiClient()
    {
        var settings = new AppSettings { SiteAddress = StubHttpMessageHandler.TestSiteAddress, ClientId = ClientId };
        HttpClient httpClient = site.CreateHttpClient();
        var userSession = new UserSession(new OAuthClient(httpClient, ClientId), new TokenStore(settings.SiteUri));
        return new SysexDbApiClient(httpClient, settings, userSession);
    }
}
