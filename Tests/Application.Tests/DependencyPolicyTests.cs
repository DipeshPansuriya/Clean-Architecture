using System.Text.RegularExpressions;
using Xunit;

namespace Application.Tests
{
    // MediatR 13+ needs a paid licence, so the repo stays on 12.x.
    public class DependencyPolicyTests
    {
        private static string Root()
        {
            DirectoryInfo? d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "Application.sln"))) d = d.Parent;
            return d!.FullName;
        }

        [Fact]
        public void MediatR_stays_below_13()
        {
            string[] versions = Directory.GetFiles(Root(), "*.csproj", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "Include=\"MediatR\"\\s+Version=\"([^\"]+)\""))
                .Select(m => m.Groups[1].Value)
                .ToArray();

            Assert.NotEmpty(versions);
            Assert.All(versions, v => Assert.StartsWith("12.", v));
        }

        [Fact]
        public void Every_nuget_update_entry_ignores_MediatR_13_and_later()
        {
            string[] nuget = File.ReadAllText(Path.Combine(Root(), ".github", "dependabot.yml"))
                .Split("- package-ecosystem:")
                .Where(e => e.TrimStart().StartsWith("\"nuget\""))
                .ToArray();

            Assert.NotEmpty(nuget);
            Assert.All(nuget, e => Assert.Matches("dependency-name: \"MediatR\"\\s+versions: \\[\">= 13\\.0\\.0\"\\]", e));
        }
    }
}
