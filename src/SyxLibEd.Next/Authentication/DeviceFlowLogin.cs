using SyxLibEd.Next.Api;

namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Sign-in with the device flow (RFC 8628): the site gives a short code, the user approves it in
/// the browser and meanwhile the program keeps asking /connect/token whether it was approved.
/// </summary>
public sealed class DeviceFlowLogin
{
    private const string AuthorizationPending = "authorization_pending";
    private const string SlowDown = "slow_down";
    private const string AccessDenied = "access_denied";
    private const string ExpiredToken = "expired_token";

    private const int DefaultPollingIntervalInSeconds = 5;

    /// <summary>On "slow_down", RFC 8628 asks to increase the interval by 5 seconds.</summary>
    private static readonly TimeSpan SlowDownIncrease = TimeSpan.FromSeconds(5);

    private readonly OAuthClient oauthClient;

    public DeviceFlowLogin(OAuthClient oauthClient)
    {
        this.oauthClient = oauthClient;
    }

    public Task<DeviceAuthorizationResponse> StartAsync(CancellationToken cancellationToken)
    {
        return oauthClient.RequestDeviceAuthorizationAsync(cancellationToken);
    }

    /// <exception cref="SysexDbApiException">The user refused, the code expired or the site gave another error.</exception>
    public async Task<TokenResponse> WaitForApprovalAsync(DeviceAuthorizationResponse authorization, CancellationToken cancellationToken)
    {
        TimeSpan pollingInterval = TimeSpan.FromSeconds(authorization.Interval ?? DefaultPollingIntervalInSeconds);
        DateTimeOffset codeExpiresAt = DateTimeOffset.UtcNow.AddSeconds(authorization.ExpiresIn);
        while (DateTimeOffset.UtcNow < codeExpiresAt)
        {
            await Task.Delay(pollingInterval, cancellationToken);
            TokenRequestResult result = await oauthClient.RequestTokenWithDeviceCodeAsync(authorization.DeviceCode, cancellationToken);
            if (result.Tokens is not null)
            {
                return result.Tokens;
            }

            pollingInterval = GetNextPollingInterval(pollingInterval, result.Error);
        }

        throw new SysexDbApiException(DescribeStop(ExpiredToken, null));
    }

    private static TimeSpan GetNextPollingInterval(TimeSpan currentInterval, OAuthErrorResponse? error)
    {
        string? errorCode = error?.Error;
        if (errorCode == AuthorizationPending)
        {
            return currentInterval;
        }

        if (errorCode == SlowDown)
        {
            return currentInterval + SlowDownIncrease;
        }

        throw new SysexDbApiException(DescribeStop(errorCode, error?.ErrorDescription));
    }

    private static string DescribeStop(string? errorCode, string? errorDescription)
    {
        return errorCode switch
        {
            AccessDenied => "Sign-in was refused on the SysexDB site.",
            ExpiredToken => "The sign-in code has expired. Click \"Sign in\" to get a new one.",
            _ => errorDescription ?? $"Sign-in failed ({errorCode ?? "unknown error"}).",
        };
    }
}
