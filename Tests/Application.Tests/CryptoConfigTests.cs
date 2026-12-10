using Application_Common;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using Xunit;

namespace Application.Tests
{
    // Statics (APISetting.Crypto) are shared, so these tests must not run in parallel with each other.
    [Collection("Statics")]
    public class CryptoConfigTests : IDisposable
    {
        private const string TestKey = "test-key-16bytes"; // test-only value, not a real key

        private readonly CryptoSetting saved = APISetting.Crypto;

        public void Dispose() => APISetting.Crypto = saved;

        [Fact]
        public void MissingConfig_FailsClearly_NamingTheVariable_NotAValue()
        {
            APISetting.Crypto = new CryptoSetting();
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => GenericFunction.key("not-a-tag-input"));
            Assert.Contains("AppSettings__Crypto__Key", ex.Message);
        }

        [Fact]
        public void ConfiguredKey_DecryptsDataEncryptedWithTheSameKeyAndIv_IvDefaultsToKey()
        {
            APISetting.Crypto = new CryptoSetting { Key = TestKey };
            string cipher = Encrypt_Decrypt.EncryptString("hello", TestKey, TestKey);

            Assert.Equal("hello", GenericFunction.key(cipher));
            Assert.Equal("hello", GenericFunction.IVKey(cipher));

            APISetting.Crypto = new CryptoSetting { Key = TestKey, IV = TestKey };
            Assert.Equal("hello", GenericFunction.key(cipher));
        }

        [Fact]
        public void SpecialInputs_ReturnConfiguredValues_NotCompiledInOnes()
        {
            APISetting.Crypto = new CryptoSetting { Key = TestKey, DefaultKey = "cfg-default-key", DefaultIV = "cfg-default-iv", TosUserId = "cfg-tos-user", TosPassword = "cfg-tos-pass" };
            string src = File.ReadAllText(Path.Combine(ExceptionBehaviorTests.FindRepoRoot(), "Infrastructure/Application_Common/GenericFunction.cs"));

            string[] tags = Regex.Matches(src, "(?:Key|input) == \"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
            Assert.Equal(4, tags.Length); // key, IVKey, 2 x Tos

            HashSet<string?> got = tags.Select(t => (string?)GenericFunction.key(t)).ToHashSet();
            Assert.Contains("cfg-default-key", got.Concat(tags.Select(t => (string?)GenericFunction.IVKey(t))).ToHashSet());
            Assert.Contains("cfg-tos-user", tags.Select(GenericFunction.TosCrendentials));
            Assert.Contains("cfg-tos-pass", tags.Select(GenericFunction.TosCrendentials));
        }

        [Fact]
        public void NoSecretLiteralsInGenericFunctionSource()
        {
            string src = File.ReadAllText(Path.Combine(ExceptionBehaviorTests.FindRepoRoot(), "Infrastructure/Application_Common/GenericFunction.cs"));
            Assert.DoesNotMatch(@"DecryptString\(\w+,\s*""", src);
            Assert.DoesNotMatch(@"value = ""[^""]+""", src);
            Assert.DoesNotMatch(@"return ""[^""]{6,}"";", src);
        }
    }
}

namespace Application.Tests
{
    [Collection("Statics")]
    public class SettingsBindingTests
    {
        [Fact]
        public void AppSettingsEnv_BindsStaticCryptoAndAuthorization()
        {
            CryptoSetting saved = APISetting.Crypto;
            AuthorizationSetting savedAuth = APISetting.Authorization;
            try
            {
                Dictionary<string, string?> cfg = new Dictionary<string, string?>
                {
                    ["AppSettings:Crypto:Key"] = "bound-key-value1",
                    ["AppSettings:Crypto:TosUserId"] = "bound-user",
                    ["AppSettings:Authorization:PlatformAdminRole"] = "Root",
                };
                IConfiguration c = new ConfigurationBuilder().AddInMemoryCollection(cfg).Build();
                c.Bind("AppSettings", new APISetting());

                Assert.Equal("bound-key-value1", APISetting.Crypto.Key);
                Assert.Equal("bound-user", APISetting.Crypto.TosUserId);
                Assert.Equal("Root", APISetting.Authorization.PlatformAdminRole);
                Assert.Equal("Admin", APISetting.Authorization.OrgAdminRole); // default kept
            }
            finally
            {
                APISetting.Crypto = saved;
                APISetting.Authorization = savedAuth;
            }
        }
    }
}
