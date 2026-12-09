using System.Text.RegularExpressions;

namespace Application_Infrastructure
{
    /// <summary>Masks secret values (password, secret, token, ...) before request/response text is stored in the log DB.</summary>
    public static class LogRedactor
    {
        public const string Mask = "***";

        private const string SecretKey = @"[^""'&?=\s:,{}]*(?:pass(?:word|wd)?|pwd|secret|token|api[_-]?key|authorization|credential|otp)[^""'&?=\s:,{}]*";

        // JSON: "key" : "value" | "key" : 123 | "key" : true
        private static readonly Regex Json = new Regex(
            "(?<k>\"" + SecretKey + "\"\\s*:\\s*)(?:\"(?:[^\"\\\\]|\\\\.)*\"|[^,}\\]\\s]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // form-urlencoded / query string: key=value
        private static readonly Regex Form = new Regex(
            "(?<k>(?:^|[?&])" + SecretKey + "=)[^&\\s]*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Redact(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            string result = Json.Replace(text, m => m.Groups["k"].Value + "\"" + Mask + "\"");
            return Form.Replace(result, m => m.Groups["k"].Value + Mask);
        }
    }
}
