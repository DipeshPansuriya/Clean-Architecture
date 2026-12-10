using System.Security.Cryptography;
using System.Text;

namespace Application_Common
{
    public sealed class LegacyReEncryptResult
    {
        public string Original { get; init; } = "";
        public string? NewValue { get; init; }   // v2 value, the same value if already v2, null if it could not be read
        public bool Converted { get; init; }     // true only when a legacy value was turned into v2
    }

    /// <summary>
    /// New values are AES-GCM (authenticated), stored as "v2:" + base64(nonce[12] | tag[16] | ciphertext).
    /// Old values (AES-ECB, no prefix) can still be read through <see cref="LegacyEcbReader"/> only.
    /// The key is the UTF-8 bytes of the configured key (16, 24 or 32 bytes), same as before. The IV argument is kept
    /// for the old signature and for reading legacy values; v2 uses a fresh random nonce for every value.
    /// </summary>
    public static class Encrypt_Decrypt
    {
        public const string V2Prefix = "v2:";
        private const int NonceSize = 12;
        private const int TagSize = 16;

        public static string? EncryptString(string plainText, string key, string ivkey)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(key);
                byte[] plain = Encoding.UTF8.GetBytes(plainText);
                byte[] blob = new byte[NonceSize + TagSize + plain.Length];
                Span<byte> nonce = blob.AsSpan(0, NonceSize);
                Span<byte> tag = blob.AsSpan(NonceSize, TagSize);
                Span<byte> cipher = blob.AsSpan(NonceSize + TagSize);
                RandomNumberGenerator.Fill(nonce);

                using (AesGcm gcm = new AesGcm(keyBytes))
                {
                    gcm.Encrypt(nonce, plain, cipher, tag);
                }
                return V2Prefix + Convert.ToBase64String(blob);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Decrypts a v2 value, or (legacy-read only) an old unprefixed value. Returns null if it cannot be read or was tampered with.</summary>
        public static string? DecryptString(string cipherText, string key, string ivkey)
        {
            if (cipherText != null && cipherText.StartsWith(V2Prefix, StringComparison.Ordinal))
            {
                return DecryptV2(cipherText, key);
            }
            return LegacyEcbReader.Decrypt(cipherText, key, ivkey);
        }

        private static string? DecryptV2(string value, string key)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(key);
                byte[] blob = Convert.FromBase64String(value.Substring(V2Prefix.Length));
                if (blob.Length < NonceSize + TagSize)
                {
                    return null;
                }
                byte[] plain = new byte[blob.Length - NonceSize - TagSize];
                using (AesGcm gcm = new AesGcm(keyBytes))
                {
                    gcm.Decrypt(blob.AsSpan(0, NonceSize), blob.AsSpan(NonceSize + TagSize), blob.AsSpan(NonceSize, TagSize), plain);
                }
                return Encoding.UTF8.GetString(plain);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Turns one stored legacy value into a v2 value. Pure function: it does not read or write any database.
        /// A value that is already v2 is returned unchanged; an unreadable one gives null.
        /// </summary>
        public static string? ReEncryptLegacy(string stored, string key, string ivkey)
        {
            if (stored == null)
            {
                return null;
            }
            if (stored.StartsWith(V2Prefix, StringComparison.Ordinal))
            {
                return stored;
            }
            string? plain = LegacyEcbReader.Decrypt(stored, key, ivkey);
            return plain == null ? null : EncryptString(plain, key, ivkey);
        }

        /// <summary>Batch form of <see cref="ReEncryptLegacy"/>. Not called anywhere automatically; a caller decides what to store.</summary>
        public static IReadOnlyList<LegacyReEncryptResult> ReEncryptAll(IEnumerable<string> storedValues, string key, string ivkey)
        {
            List<LegacyReEncryptResult> results = new List<LegacyReEncryptResult>();
            foreach (string stored in storedValues)
            {
                bool isV2 = stored != null && stored.StartsWith(V2Prefix, StringComparison.Ordinal);
                string? next = ReEncryptLegacy(stored!, key, ivkey);
                results.Add(new LegacyReEncryptResult { Original = stored!, NewValue = next, Converted = next != null && !isV2 });
            }
            return results;
        }
    }
}
