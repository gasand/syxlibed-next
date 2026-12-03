using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SyxLibEd.Next.Authentication;

namespace SyxLibEd.Next.Api;

/// <summary>
/// Calls to the SysexDB public API (/api/v1). When the user is signed in their access token
/// is used, otherwise the header with the client ID of the app.
/// </summary>
public sealed class SysexDbApiClient
{
    private const string ApiBasePath = "api/v1/";
    private const string ClientIdHeaderName = "SysexDB-Client-Id";
    private const string BearerScheme = "Bearer";

    /// <summary>The largest value the API accepts: one page is enough for a test program.</summary>
    public const int PageSize = 100;
    private const int FirstPage = 1;

    /// <summary>A device merged into another answers 301; more than a few hops would mean a loop.</summary>
    private const int MaximumRedirects = 5;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient httpClient;
    private readonly Uri apiBaseUri;
    private readonly string clientId;
    private readonly UserSession userSession;

    /// <param name="httpClient">With automatic redirects turned off: see <see cref="SendFollowingRedirectsAsync"/>.</param>
    public SysexDbApiClient(HttpClient httpClient, AppSettings settings, UserSession userSession)
    {
        this.httpClient = httpClient;
        apiBaseUri = new Uri(settings.SiteUri, ApiBasePath);
        clientId = settings.ClientId;
        this.userSession = userSession;
    }

    public Task<PageResponse<DeviceResponse>> SearchDevicesAsync(string searchText, CancellationToken cancellationToken)
    {
        string address = $"devices?q={Uri.EscapeDataString(searchText)}&page={FirstPage}&pageSize={PageSize}";
        return GetJsonAsync<PageResponse<DeviceResponse>>(address, cancellationToken);
    }

    public Task<PageResponse<SysexMessageResponse>> GetDeviceSysexAsync(int deviceId, CancellationToken cancellationToken)
    {
        string address = $"devices/{deviceId}/sysex?page={FirstPage}&pageSize={PageSize}";
        return GetJsonAsync<PageResponse<SysexMessageResponse>>(address, cancellationToken);
    }

    public Task<PageResponse<SysexMessageResponse>> GetMySysexAsync(CancellationToken cancellationToken)
    {
        string address = $"me/sysex?page={FirstPage}&pageSize={PageSize}";
        return GetJsonAsync<PageResponse<SysexMessageResponse>>(address, cancellationToken);
    }

    public Task<UserProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken)
    {
        return GetJsonAsync<UserProfileResponse>("me", cancellationToken);
    }

    /// <summary>The bytes of the file exactly as they were uploaded. The site counts this as a download.</summary>
    public async Task<byte[]> DownloadSysexContentAsync(int sysexId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync($"sysex/{sysexId}/content", cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private async Task<TResponse> GetJsonAsync<TResponse>(string relativeAddress, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(relativeAddress, cancellationToken);
        TResponse? value = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        return value ?? throw new SysexDbApiException("The site sent an empty answer.");
    }

    /// <exception cref="SysexDbApiException">The site answered with an error.</exception>
    private async Task<HttpResponseMessage> SendAsync(string relativeAddress, CancellationToken cancellationToken)
    {
        var address = new Uri(apiBaseUri, relativeAddress);
        string? accessToken = await userSession.GetAccessTokenAsync(cancellationToken);
        HttpResponseMessage response = await SendFollowingRedirectsAsync(address, accessToken, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && accessToken is not null)
        {
            response.Dispose();
            accessToken = await userSession.RefreshAfterRejectionAsync(accessToken, cancellationToken);
            response = await SendFollowingRedirectsAsync(address, accessToken, cancellationToken);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        string errorMessage = await ErrorResponseReader.ReadErrorMessageAsync(response, cancellationToken);
        response.Dispose();
        throw new SysexDbApiException(errorMessage);
    }

    /// <summary>
    /// Redirects are followed by hand because HttpClient, when it follows them itself, drops
    /// the Authorization header: the merged device would answer 401 instead of the data.
    /// </summary>
    private async Task<HttpResponseMessage> SendFollowingRedirectsAsync(Uri address, string? accessToken, CancellationToken cancellationToken)
    {
        HttpResponseMessage response = await SendOnceAsync(address, accessToken, cancellationToken);
        for (int redirectCount = 0; redirectCount < MaximumRedirects && IsRedirect(response); redirectCount++)
        {
            Uri? location = response.Headers.Location;
            if (location is null)
            {
                break;
            }

            address = new Uri(address, location);
            response.Dispose();
            response = await SendOnceAsync(address, accessToken, cancellationToken);
        }

        return response;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(Uri address, string? accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (accessToken is null)
        {
            request.Headers.Add(ClientIdHeaderName, clientId);
        }
        else
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, accessToken);
        }

        return await httpClient.SendAsync(request, cancellationToken);
    }

    private static bool IsRedirect(HttpResponseMessage response)
    {
        return response.StatusCode is HttpStatusCode.MovedPermanently
            or HttpStatusCode.Found
            or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect;
    }
}
