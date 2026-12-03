using System.Net;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;

namespace SyxLibEd.Next.Tests.Authentication;

public class DeviceFlowLoginTests
{
    private const string ClientId = "test-client";

    private readonly StubHttpMessageHandler site = new();

    [Fact]
    public async Task Start_AsksForADeviceCodeWithTheScopes()
    {
        site.AddJsonResponse(HttpStatusCode.OK, """
            {"device_code":"device-1","user_code":"ABCD-EFGH","verification_uri":"http://localhost:5175/activate",
            "verification_uri_complete":"http://localhost:5175/activate?user_code=ABCD-EFGH","expires_in":600,"interval":5}
            """);

        DeviceAuthorizationResponse authorization = await CreateLogin().StartAsync(CancellationToken.None);

        Assert.Equal("http://localhost:5175/connect/device", site.Requests[0].RequestUri?.ToString());
        Assert.Equal("client_id=test-client&scope=profile+sysex.read", site.RequestBodies[0]);
        Assert.Equal("ABCD-EFGH", authorization.UserCode);
        Assert.Equal("http://localhost:5175/activate?user_code=ABCD-EFGH", authorization.VerificationUriComplete);
        Assert.Equal(5, authorization.Interval);
    }

    [Fact]
    public async Task WaitForApproval_KeepsAskingWhileAuthorizationIsPending()
    {
        site.AddJsonResponse(HttpStatusCode.BadRequest, """{"error":"authorization_pending"}""");
        site.AddJsonResponse(HttpStatusCode.OK, """{"access_token":"access-1","refresh_token":"refresh-1","expires_in":3600,"token_type":"Bearer"}""");

        TokenResponse tokens = await CreateLogin().WaitForApprovalAsync(CreateAuthorization(expiresInSeconds: 60), CancellationToken.None);

        Assert.Equal("access-1", tokens.AccessToken);
        Assert.Equal("refresh-1", tokens.RefreshToken);
        Assert.Equal(3600, tokens.ExpiresIn);
        Assert.Equal(2, site.Requests.Count);
        Assert.Equal(
            "grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Adevice_code&device_code=device-1&client_id=test-client",
            site.RequestBodies[0]);
    }

    [Fact]
    public async Task WaitForApproval_StopsWhenTheUserRefuses()
    {
        site.AddJsonResponse(HttpStatusCode.BadRequest, """{"error":"access_denied"}""");

        var exception = await Assert.ThrowsAsync<SysexDbApiException>(
            () => CreateLogin().WaitForApprovalAsync(CreateAuthorization(expiresInSeconds: 60), CancellationToken.None));

        Assert.Contains("refused", exception.Message);
    }

    [Fact]
    public async Task WaitForApproval_StopsWhenTheCodeHasExpired()
    {
        var exception = await Assert.ThrowsAsync<SysexDbApiException>(
            () => CreateLogin().WaitForApprovalAsync(CreateAuthorization(expiresInSeconds: 0), CancellationToken.None));

        Assert.Contains("expired", exception.Message);
        Assert.Empty(site.Requests);
    }

    private DeviceFlowLogin CreateLogin()
    {
        return new DeviceFlowLogin(new OAuthClient(site.CreateHttpClient(), ClientId));
    }

    /// <summary>Zero interval: the tests must not wait the real seconds of the polling.</summary>
    private static DeviceAuthorizationResponse CreateAuthorization(int expiresInSeconds)
    {
        return new DeviceAuthorizationResponse("device-1", "ABCD-EFGH", "http://localhost:5175/activate", null, expiresInSeconds, 0);
    }
}
