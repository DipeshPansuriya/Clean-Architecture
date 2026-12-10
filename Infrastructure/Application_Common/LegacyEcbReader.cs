using System.Security.Cryptography;
using System.Text;

namespace Application_Common
{
    /// <summary>
    /// LEGACY READ ONLY. Old stored values were written with AES-ECB (no integrity check, equal blocks give equal output).
    /// This class can only decrypt them so existing data stays readable until it is re-encrypted to "v2:" (AES-GCM)
    /// with <see cref="Encrypt_Decrypt.ReEncryptLegacy"/>. Never add an encrypt method here. Remove this file once no legacy values remain.
    /// </summary>
    internal static class LegacyEcbReader
    {
        internal static string? Decrypt(string cipherText, string key, string ivkey)
        {
            try
            {
                byte[] keybytes = Encoding.UTF8.GetBytes(key);
                byte[] encryptedBytes = Convert.FromBase64String(cipherText);
                using (Aes aes = Aes.Create())
                {
                    aes.Key = keybytes;
                    byte[] secret = aes.DecryptEcb(encryptedBytes, PaddingMode.PKCS7);
                    return Encoding.ASCII.GetString(secret); // same decoding the old code used
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
