using System.Net.Http.Json;
using System.Text.Json;
using SyxLibEd.Next.Api;

namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Calls to the OAuth endpoints of the site (/connect/...). Public client: no secret, only
/// the client_id, and the user's password never passes through here.
/// </summary>
public sealed class OAuthClient
{
    private const string DeviceAuthorizationPath = "connect/device";
    private const string TokenPath = "connect/token";
    private const string RevocationPath = "connect/revoke";

    private const string DeviceCodeGrantType = "urn:ietf:params:oauth:grant-type:device_code";
    private const string RefreshTokenGrantType = "refresh_token";
    private const string RequestedScopes = "profile sysex.read";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient httpClient;
    private readonly string clientId;

    public OAuthClient(HttpClient httpClient, string clientId)
    {
        this.httpClient = httpClient;
        this.clientId = clientId;
    }

    public async Task<DeviceAuthorizationResponse> RequestDeviceAuthorizationAsync(CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["scope"] = RequestedScopes,
        };
        using HttpResponseMessage response = await httpClient.PostAsync(DeviceAuthorizationPath, new FormUrlEncodedContent(form), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new SysexDbApiException(await ReadErrorMessageAsync(response, cancellationToken));
        }

        return await ReadJsonAsync<DeviceAuthorizationResponse>(response, cancellationToken);
    }

    public async Task<TokenRequestResult> RequestTokenWithDeviceCodeAsync(string deviceCode, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = DeviceCodeGrantType,
            ["device_code"] = deviceCode,
            ["client_id"] = clientId,
        };
        return await RequestTokenAsync(form, cancellationToken);
    }

    public async Task<TokenRequestResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = RefreshTokenGrantType,
            ["refresh_token"] = refreshToken,
            ["client_id"] = clientId,
        };
        return await RequestTokenAsync(form, cancellationToken);
    }

    public async Task RevokeAsync(string token, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["token"] = token,
            ["client_id"] = clientId,
        };
        using HttpResponseMessage response = await httpClient.PostAsync(RevocationPath, new FormUrlEncodedContent(form), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new SysexDbApiException(await ReadErrorMessageAsync(response, cancellationToken));
        }
    }

    /// <summary>
    /// An OAuth error (400 with "error") becomes a result, because the caller has to decide what
    /// to do (wait, slow down, sign in again). Any other error response is an exception.
    /// </summary>
    private async Task<TokenRequestResult> RequestTokenAsync(Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await httpClient.PostAsync(TokenPath, new FormUrlEncodedContent(form), cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            TokenResponse tokens = await ReadJsonAsync<TokenResponse>(response, cancellationToken);
            return new TokenRequestResult(tokens, null);
        }

        OAuthErrorResponse? error = await TryReadOAuthErrorAsync(response, cancellationToken);
        if (error is null)
        {
            throw new SysexDbApiException(await ErrorResponseReader.ReadErrorMessageAsync(response, cancellationToken));
        }

        return new TokenRequestResult(null, error);
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        OAuthErrorResponse? error = await TryReadOAuthErrorAsync(response, cancellationToken);
        if (error is null)
        {
            return await ErrorResponseReader.ReadErrorMessageAsync(response, cancellationToken);
        }

        return error.ErrorDescription ?? error.Error ?? "The site refused the request.";
    }

    /// <summary>
    /// The response body stays in memory (HttpClient reads all of it), so if it turns out not to
    /// be an OAuth error it can be read again as Problem Details.
    /// </summary>
    private static async Task<OAuthErrorResponse?> TryReadOAuthErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            OAuthErrorResponse? error = await response.Content.ReadFromJsonAsync<OAuthErrorResponse>(JsonOptions, cancellationToken);
            return error?.Error is null ? null : error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<TResponse> ReadJsonAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        TResponse? value = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        return value ?? throw new SysexDbApiException("The site sent an empty answer.");
    }
}
