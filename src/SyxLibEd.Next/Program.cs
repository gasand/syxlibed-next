using System.Net.Http.Headers;
using System.Text.Json;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;
using SyxLibEd.Next.Ui;

namespace SyxLibEd.Next;

public static class Program
{
    private const string ProductName = "SyxLibEd.Next";
    private const string ProductVersion = "0.1";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    [STAThread]
    public static void Main()
    {
        ApplicationConfiguration.Initialize();
        AppSettings? settings = LoadSettingsOrShowError();
        if (settings is null)
        {
            return;
        }

        using HttpClient httpClient = CreateHttpClient(settings);
        var oauthClient = new OAuthClient(httpClient, settings.ClientId);
        var userSession = new UserSession(oauthClient, new TokenStore(settings.SiteUri));
        var apiClient = new SysexDbApiClient(httpClient, settings, userSession);
        var deviceFlowLogin = new DeviceFlowLogin(oauthClient);
        Application.Run(new MainForm(settings, apiClient, userSession, deviceFlowLogin));
    }

    private static AppSettings? LoadSettingsOrShowError()
    {
        try
        {
            return AppSettings.Load(AppContext.BaseDirectory);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            MessageBox.Show($"{AppSettings.FileName} is not valid: {exception.Message}", ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }

    /// <summary>
    /// A single HttpClient for the whole program. Automatic redirects are turned off because
    /// SysexDbApiClient follows them itself, so the Authorization header is not lost.
    /// </summary>
    private static HttpClient CreateHttpClient(AppSettings settings)
    {
        var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = settings.SiteUri,
            Timeout = RequestTimeout,
        };
        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(ProductName, ProductVersion));
        return httpClient;
    }
}
