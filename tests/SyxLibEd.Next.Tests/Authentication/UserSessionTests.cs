using System.Net;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;

namespace SyxLibEd.Next.Tests.Authentication;

public class UserSessionTests
{
    private const string ClientId = "test-client";

    private readonly StubHttpMessageHandler site = new();

    [Fact]
    public async Task RejectedRefreshToken_ForgetsTheSignInAndRaisesSessionExpired()
    {
        // A made-up address for the token file: the test does not touch a real saved sign-in.
        var tokenStore = new TokenStore(new Uri($"http://session-test-{Guid.NewGuid():N}.invalid/"));
        var userSession = new UserSession(new OAuthClient(site.CreateHttpClient(), ClientId), tokenStore);
        bool isSessionExpiredRaised = false;
        userSession.SessionExpired += (sender, eventArgs) => isSessionExpiredRaised = true;
        await userSession.SignInAsync(new TokenResponse("access-1", "refresh-1", ExpiresIn: 0), CancellationToken.None);
        site.AddJsonResponse(HttpStatusCode.BadRequest, """{"error":"invalid_grant"}""");

        await Assert.ThrowsAsync<SysexDbApiException>(() => userSession.GetAccessTokenAsync(CancellationToken.None));

        Assert.True(isSessionExpiredRaised);
        Assert.False(userSession.IsSignedIn);
        Assert.Null(await tokenStore.LoadRefreshTokenAsync(CancellationToken.None));
    }
}
