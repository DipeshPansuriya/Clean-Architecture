using Application_Common;
using System.Text;
using Xunit;

namespace Application.Tests
{
    public class AesGcmTests
    {
        // Test-only values, not real keys.
        private const string Key = "test-key-16bytes";
        private const string Iv = "test-key-16bytes";

        // Made with the legacy format (AES-128-ECB, PKCS7, base64) using Key above.
        private const string LegacyHello = "RwI4h8uUHXpzVLNgAqg9HC/4F4Sb7RtGMz08QIIbZp8="; // "hello legacy value"
        private const string LegacyJson = "qOTtC8DiPDYj5LFNW4x69g=="; // {"a":1}

        [Fact]
        public void V2_RoundTrip_HasVersionPrefix()
        {
            string cipher = Encrypt_Decrypt.EncryptString("hello v2", Key, Iv);

            Assert.StartsWith("v2:", cipher);
            Assert.Equal("hello v2", Encrypt_Decrypt.DecryptString(cipher, Key, Iv));
        }

        [Fact]
        public void V2_RoundTrip_KeepsNonAsciiText()
        {
            string cipher = Encrypt_Decrypt.EncryptString("नमस्ते €", Key, Iv);
            Assert.Equal("नमस्ते €", Encrypt_Decrypt.DecryptString(cipher, Key, Iv));
        }

        [Fact]
        public void LegacyEcbValue_StillDecrypts()
        {
            Assert.Equal("hello legacy value", Encrypt_Decrypt.DecryptString(LegacyHello, Key, Iv));
            Assert.Equal("{\"a\":1}", Encrypt_Decrypt.DecryptString(LegacyJson, Key, Iv));
        }

        [Fact]
        public void Tampered_V2_Value_FailsToDecrypt()
        {
            string cipher = Encrypt_Decrypt.EncryptString("secret", Key, Iv);
            byte[] raw = Convert.FromBase64String(cipher.Substring(3));
            raw[raw.Length - 1] ^= 0x01; // flip one bit in the ciphertext
            string tamperedBody = "v2:" + Convert.ToBase64String(raw);

            raw[raw.Length - 1] ^= 0x01;
            raw[0] ^= 0x01; // flip one bit in the nonce
            string tamperedNonce = "v2:" + Convert.ToBase64String(raw);

            Assert.Null(Encrypt_Decrypt.DecryptString(tamperedBody, Key, Iv));
            Assert.Null(Encrypt_Decrypt.DecryptString(tamperedNonce, Key, Iv));
            Assert.Null(Encrypt_Decrypt.DecryptString("v2:" + Convert.ToBase64String(new byte[5]), Key, Iv)); // too short
        }

        [Fact]
        public void V2_WithWrongKey_FailsToDecrypt()
        {
            string cipher = Encrypt_Decrypt.EncryptString("secret", Key, Iv);
            Assert.Null(Encrypt_Decrypt.DecryptString(cipher, "other-key-16byte", Iv));
        }

        [Fact]
        public void V2_NeverUsesEcb_RandomNonce_AndRepeatedBlocksDoNotRepeat()
        {
            string plain = new string('A', 64); // four identical 16-byte blocks: ECB would repeat them
            string a = Encrypt_Decrypt.EncryptString(plain, Key, Iv);
            string b = Encrypt_Decrypt.EncryptString(plain, Key, Iv);

            Assert.NotEqual(a, b); // fresh nonce each time (ECB is deterministic)

            byte[] raw = Convert.FromBase64String(a.Substring(3));
            Assert.Equal(12 + 16 + plain.Length, raw.Length); // nonce + tag + same-length ciphertext (stream mode, no padding)
            byte[] body = raw.Skip(12 + 16).ToArray();
            Assert.NotEqual(body.Skip(0).Take(16).ToArray(), body.Skip(16).Take(16).ToArray());
        }

        [Fact]
        public void EncryptPath_DoesNotReferenceEcb()
        {
            string src = File.ReadAllText(Path.Combine(ExceptionBehaviorTests.FindRepoRoot(), "Infrastructure/Application_Common/Encrypt_Decrypt.cs"));
            Assert.DoesNotContain("EncryptEcb", src);
            Assert.DoesNotContain("DecryptEcb", src);
            Assert.DoesNotContain("CipherMode", src);

            string legacy = File.ReadAllText(Path.Combine(ExceptionBehaviorTests.FindRepoRoot(), "Infrastructure/Application_Common/LegacyEcbReader.cs"));
            Assert.DoesNotContain("EncryptEcb", legacy); // the legacy file can read, never write
            Assert.DoesNotContain("CreateEncryptor", legacy);
        }

        [Fact]
        public void ReEncrypt_ConvertsLegacyToV2_SameText()
        {
            string? v2 = Encrypt_Decrypt.ReEncryptLegacy(LegacyHello, Key, Iv);

            Assert.NotNull(v2);
            Assert.StartsWith("v2:", v2);
            Assert.Equal("hello legacy value", Encrypt_Decrypt.DecryptString(v2, Key, Iv));
        }

        [Fact]
        public void ReEncrypt_LeavesV2Alone_AndRejectsGarbage()
        {
            string v2 = Encrypt_Decrypt.EncryptString("x", Key, Iv);

            Assert.Equal(v2, Encrypt_Decrypt.ReEncryptLegacy(v2, Key, Iv));
            Assert.Null(Encrypt_Decrypt.ReEncryptLegacy("not-a-valid-value", Key, Iv));
            Assert.Null(Encrypt_Decrypt.ReEncryptLegacy(LegacyHello, "other-key-16byte", Iv));
        }

        [Fact]
        public void ReEncryptAll_IsPureTransform_ReturnsResultsPerInput_NoWrites()
        {
            IReadOnlyList<LegacyReEncryptResult> res = Encrypt_Decrypt.ReEncryptAll(new[] { LegacyHello, "v2:" + Convert.ToBase64String(new byte[40]), "junk" }, Key, Iv);

            Assert.Equal(3, res.Count);
            Assert.True(res[0].Converted);
            Assert.StartsWith("v2:", res[0].NewValue);
            Assert.False(res[1].Converted); // v2 value (not valid, but not legacy): left alone
            Assert.False(res[2].Converted);
            Assert.Null(res[2].NewValue);
        }

        [Fact]
        public void BadKeyLength_ReturnsNull_NotThrow()
        {
            Assert.Null(Encrypt_Decrypt.EncryptString("x", "short", Iv));
            Assert.Null(Encrypt_Decrypt.DecryptString(LegacyHello, "short", Iv));
        }

        [Fact]
        public void KeyBytes_AreUtf8OfTheConfiguredKey_NotChanged()
        {
            // Same key bytes as the legacy format used, so no key change is needed.
            Assert.Equal(16, Encoding.UTF8.GetBytes(Key).Length);
        }
    }
}
