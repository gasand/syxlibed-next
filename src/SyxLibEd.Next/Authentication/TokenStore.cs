using System.Security.Cryptography;
using System.Text;

namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Keeps the refresh token between runs, encrypted with DPAPI for the current Windows user,
/// in %APPDATA%\SyxLibEd.Next. One file per site, so that switching between a development
/// site and the real one does not mix the tokens.
/// </summary>
public sealed class TokenStore
{
    private const string FolderName = "SyxLibEd.Next";

    /// <summary>Additional entropy: another program of the same user does not decrypt the file by accident.</summary>
    private static readonly byte[] AdditionalEntropy = Encoding.UTF8.GetBytes("SyxLibEd.Next refresh token");

    private readonly string folderPath;
    private readonly string filePath;

    public TokenStore(Uri siteUri)
    {
        folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), FolderName);
        filePath = Path.Combine(folderPath, $"refresh-token-{siteUri.Host}-{siteUri.Port}.bin");
    }

    public async Task<string?> LoadRefreshTokenAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }

        byte[] protectedBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        try
        {
            byte[] tokenBytes = ProtectedData.Unprotect(protectedBytes, AdditionalEntropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(tokenBytes);
        }
        catch (CryptographicException)
        {
            // The file is damaged or was encrypted by another Windows user: it cannot be recovered,
            // so it is deleted and the user signs in again.
            DeleteRefreshToken();
            return null;
        }
    }

    public async Task SaveRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        byte[] tokenBytes = Encoding.UTF8.GetBytes(refreshToken);
        byte[] protectedBytes = ProtectedData.Protect(tokenBytes, AdditionalEntropy, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(folderPath);
        await File.WriteAllBytesAsync(filePath, protectedBytes, cancellationToken);
    }

    public void DeleteRefreshToken()
    {
        File.Delete(filePath);
    }
}
