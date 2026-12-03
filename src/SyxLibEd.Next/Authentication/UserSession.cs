using SyxLibEd.Next.Api;

namespace SyxLibEd.Next.Authentication;

/// <summary>
/// The tokens of the signed-in user: gives a valid access token to whoever calls the API and
/// renews it with the refresh token when it expires (it lasts one hour).
/// </summary>
public sealed class UserSession
{
    /// <summary>
    /// The token is renewed one minute before it expires, so that a call started right at the
    /// end does not reach the site with a token that has already expired.
    /// </summary>
    private static readonly TimeSpan ExpirationMargin = TimeSpan.FromMinutes(1);

    private const string SessionExpiredMessage = "Your SysexDB sign-in is no longer valid. Please sign in again.";

    private readonly OAuthClient oauthClient;
    private readonly TokenStore tokenStore;

    /// <summary>
    /// The refresh token changes at every renewal and the old one stops working: two renewals
    /// in parallel with the same token would lose the sign-in. One at a time.
    /// </summary>
    private readonly SemaphoreSlim refreshLock = new(1, 1);

    private string? accessToken;
    private DateTimeOffset accessTokenExpiresAt;
    private string? refreshToken;

    public UserSession(OAuthClient oauthClient, TokenStore tokenStore)
    {
        this.oauthClient = oauthClient;
        this.tokenStore = tokenStore;
    }

    /// <summary>
    /// The site refused the refresh token (revoked from "Connected apps", password changed,
    /// expired) and the local sign-in was forgotten: the window must show it at once, not only
    /// at the next Sign out.
    /// </summary>
    public event EventHandler? SessionExpired;

    /// <summary>The site always issues a refresh token, so having one means being signed in.</summary>
    public bool IsSignedIn => refreshToken is not null;

    public async Task SignInAsync(TokenResponse tokens, CancellationToken cancellationToken)
    {
        await KeepTokensAsync(tokens, cancellationToken);
    }

    /// <summary>
    /// Restores the sign-in saved by the previous run.
    /// </summary>
    /// <returns>False if there was no saved sign-in.</returns>
    /// <exception cref="SysexDbApiException">The saved sign-in is no longer valid (and was forgotten) or the site gave an error.</exception>
    public async Task<bool> TryRestoreAsync(CancellationToken cancellationToken)
    {
        refreshToken = await tokenStore.LoadRefreshTokenAsync(cancellationToken);
        if (refreshToken is null)
        {
            return false;
        }

        await RefreshUnderLockAsync(cancellationToken);
        return IsSignedIn;
    }

    /// <returns>Null if the user is not signed in: the call will go out with the client ID only.</returns>
    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (refreshToken is null)
        {
            return null;
        }

        if (IsAccessTokenExpired())
        {
            await RefreshUnderLockAsync(cancellationToken);
        }

        return accessToken;
    }

    /// <summary>
    /// The site answered 401 to a call made with this token (for example because it was revoked).
    /// If another call has already renewed the token in the meantime, the new one is used.
    /// </summary>
    public async Task<string?> RefreshAfterRejectionAsync(string rejectedAccessToken, CancellationToken cancellationToken)
    {
        if (accessToken == rejectedAccessToken)
        {
            accessToken = null;
        }

        return await GetAccessTokenAsync(cancellationToken);
    }

    /// <summary>
    /// The local sign-in is deleted anyway, even if revoking it on the site fails: the user
    /// asked to sign out. In that case the exception reaches the caller.
    /// </summary>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        string? tokenToRevoke = refreshToken;
        ForgetTokens();
        if (tokenToRevoke is null)
        {
            return;
        }

        await oauthClient.RevokeAsync(tokenToRevoke, cancellationToken);
    }

    private bool IsAccessTokenExpired()
    {
        return accessToken is null || DateTimeOffset.UtcNow >= accessTokenExpiresAt - ExpirationMargin;
    }

    private async Task RefreshUnderLockAsync(CancellationToken cancellationToken)
    {
        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            await RefreshIfStillNeededAsync(cancellationToken);
        }
        finally
        {
            refreshLock.Release();
        }
    }

    private async Task RefreshIfStillNeededAsync(CancellationToken cancellationToken)
    {
        if (refreshToken is null || !IsAccessTokenExpired())
        {
            return;
        }

        TokenRequestResult result = await oauthClient.RefreshAsync(refreshToken, cancellationToken);
        if (result.Tokens is null)
        {
            // OAuth error (usually invalid_grant): the token expired, was revoked, or the password changed.
            ForgetTokens();
            SessionExpired?.Invoke(this, EventArgs.Empty);
            throw new SysexDbApiException(SessionExpiredMessage);
        }

        await KeepTokensAsync(result.Tokens, cancellationToken);
    }

    /// <summary>
    /// The new refresh token must be saved at once: the old one no longer works.
    /// </summary>
    private async Task KeepTokensAsync(TokenResponse tokens, CancellationToken cancellationToken)
    {
        accessToken = tokens.AccessToken;
        accessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn);
        refreshToken = tokens.RefreshToken ?? refreshToken;
        if (refreshToken is not null)
        {
            await tokenStore.SaveRefreshTokenAsync(refreshToken, cancellationToken);
        }
    }

    private void ForgetTokens()
    {
        accessToken = null;
        refreshToken = null;
        tokenStore.DeleteRefreshToken();
    }
}
